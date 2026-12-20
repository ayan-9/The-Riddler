# Renders SSML jobs with the Windows OneCore voices (George, Mark, David, Susan...), which follow
# SSML prosody far better than the old SAPI "Desktop" voices. Input: JSON [{voice, ssml, out}].
param([Parameter(Mandatory)][string]$Jobs)
Add-Type -AssemblyName System.Runtime.WindowsRuntime
$null = [Windows.Media.SpeechSynthesis.SpeechSynthesizer,Windows.Media.SpeechSynthesis,ContentType=WindowsRuntime]
$null = [Windows.Storage.Streams.DataReader,Windows.Storage.Streams,ContentType=WindowsRuntime]
$asTask = ([System.WindowsRuntimeSystemExtensions].GetMethods() | ? { $_.Name -eq 'AsTask' -and $_.GetParameters().Count -eq 1 -and $_.GetParameters()[0].ParameterType.Name -eq 'IAsyncOperation`1' })[0]
function Await($op, [Type]$t) { $task = $asTask.MakeGenericMethod($t).Invoke($null, @($op)); $task.Wait() | Out-Null; $task.Result }
$all = [Windows.Media.SpeechSynthesis.SpeechSynthesizer]::AllVoices
$s = New-Object Windows.Media.SpeechSynthesis.SpeechSynthesizer
$n = 0
foreach ($j in (Get-Content -Raw $Jobs | ConvertFrom-Json)) {
    $v = $all | ? { $_.DisplayName -eq $j.voice } | Select -First 1
    if (-not $v) { Write-Warning "voice $($j.voice) not installed"; continue }
    $s.Voice = $v
    $stream = Await ($s.SynthesizeSsmlToStreamAsync($j.ssml)) ([Windows.Media.SpeechSynthesis.SpeechSynthesisStream])
    $size = [uint32]$stream.Size
    $r = New-Object Windows.Storage.Streams.DataReader($stream.GetInputStreamAt(0))
    $null = Await ($r.LoadAsync($size)) ([uint32])
    $b = New-Object byte[] $size; $r.ReadBytes($b)
    New-Item -ItemType Directory -Force -Path (Split-Path $j.out) | Out-Null
    [IO.File]::WriteAllBytes($j.out, $b); $n++
}
"rendered $n"
