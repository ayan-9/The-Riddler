# Generates the TEMPORARY scratch voices for every line in dialogue_database.json.
# Each line is directed from its emotion tag (pace, pitch, pauses, emphasis, laughs) by
# Tools/voice_tool.py and rendered with the Windows OneCore voices (George, Mark, David, Susan).
# These are placeholders until real actors are recorded: drop recorded takes into
# The Riddler > Audio Library in Unity (or over the same file names) - no code changes needed.
param([string]$Root = (Split-Path -Parent $PSScriptRoot))
$jobs = Join-Path $env:TEMP "riddler_voice_jobs.json"
python (Join-Path $Root "Tools/voice_tool.py") build $jobs
& (Join-Path $Root "Tools/synth_ssml.ps1") -Jobs $jobs
python (Join-Path $Root "Tools/voice_tool.py") post
