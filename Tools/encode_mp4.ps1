# Encodes an image sequence plus audio layers to MP4 with Windows' built-in media composer
# (Windows.Media.Editing), so no ffmpeg is needed.
#   -Clips  text file, one "image_path|seconds" per line, in order
#   -Audio  text file, one "audio_path|delay_seconds|volume" per line (first line = music)
param([Parameter(Mandatory)][string]$Clips, [string]$Audio, [Parameter(Mandatory)][string]$Out)
Add-Type -AssemblyName System.Runtime.WindowsRuntime
$null = [Windows.Media.Editing.MediaComposition,Windows.Media.Editing,ContentType=WindowsRuntime]
$null = [Windows.Media.Editing.MediaClip,Windows.Media.Editing,ContentType=WindowsRuntime]
$null = [Windows.Media.Editing.BackgroundAudioTrack,Windows.Media.Editing,ContentType=WindowsRuntime]
$null = [Windows.Storage.StorageFile,Windows.Storage,ContentType=WindowsRuntime]
$null = [Windows.Media.MediaProperties.MediaEncodingProfile,Windows.Media.MediaProperties,ContentType=WindowsRuntime]
$m = [System.WindowsRuntimeSystemExtensions].GetMethods()
$asTask1 = ($m | ? { $_.Name -eq 'AsTask' -and $_.GetParameters().Count -eq 1 -and $_.GetParameters()[0].ParameterType.Name -eq 'IAsyncOperation`1' })[0]
$asTaskP = ($m | ? { $_.Name -eq 'AsTask' -and $_.GetParameters().Count -eq 1 -and $_.GetParameters()[0].ParameterType.Name -eq 'IAsyncOperationWithProgress`2' })[0]
function Await($op, [Type]$t) { $task = $asTask1.MakeGenericMethod($t).Invoke($null, @($op)); $task.Wait() | Out-Null; $task.Result }
function File([string]$p) { Await ([Windows.Storage.StorageFile]::GetFileFromPathAsync($p)) ([Windows.Storage.StorageFile]) }
$comp = New-Object Windows.Media.Editing.MediaComposition
$addClip = [System.Collections.Generic.ICollection[Windows.Media.Editing.MediaClip]].GetMethod('Add')
$addAudio = [System.Collections.Generic.ICollection[Windows.Media.Editing.BackgroundAudioTrack]].GetMethod('Add')
$n = 0
foreach ($line in Get-Content $Clips) {
    if (-not $line) { continue }
    $p, $sec = $line.Split('|')
    $dur = [TimeSpan]::FromTicks([long]([double]$sec * 10000000))
    $clip = Await ([Windows.Media.Editing.MediaClip]::CreateFromImageFileAsync((File $p), $dur)) ([Windows.Media.Editing.MediaClip])
    $null = $addClip.Invoke($comp.Clips, @($clip)); $n++
    if ($n % 200 -eq 0) { "clips $n" }
}
if ($Audio) {
    foreach ($line in Get-Content $Audio) {
        if (-not $line) { continue }
        $p, $delay, $vol = $line.Split('|')
        $bg = Await ([Windows.Media.Editing.BackgroundAudioTrack]::CreateFromFileAsync((File $p))) ([Windows.Media.Editing.BackgroundAudioTrack])
        $bg.Delay = [TimeSpan]::FromTicks([long]([double]$delay * 10000000))
        $bg.Volume = [double]$vol
        $null = $addAudio.Invoke($comp.BackgroundAudioTracks, @($bg))
    }
}
$dir = Split-Path $Out; $name = Split-Path $Out -Leaf
New-Item -ItemType Directory -Force -Path $dir | Out-Null
$folder = Await ([Windows.Storage.StorageFolder]::GetFolderFromPathAsync($dir)) ([Windows.Storage.StorageFolder])
$outFile = Await ($folder.CreateFileAsync($name, [Windows.Storage.CreationCollisionOption]::ReplaceExisting)) ([Windows.Storage.StorageFile])
$profile = [Windows.Media.MediaProperties.MediaEncodingProfile]::CreateMp4([Windows.Media.MediaProperties.VideoEncodingQuality]::HD1080p)
$profile.Video.Bitrate = 20000000
$profile.Video.FrameRate.Numerator = 24; $profile.Video.FrameRate.Denominator = 1
$op = $comp.RenderToFileAsync($outFile, [Windows.Media.Editing.MediaTrimmingPreference]::Precise, $profile)
$task = $asTaskP.MakeGenericMethod([Windows.Media.Transcoding.TranscodeFailureReason], [double]).Invoke($null, @($op))
$task.Wait() | Out-Null
"encoded $n clips -> $Out ($($task.Result))"
