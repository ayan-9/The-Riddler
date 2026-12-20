# Generates the TEMPORARY scratch voices for the lines written at run time (a shop worker's chatter, a witness
# repeating what the masked man told them...). Run after anything in SeededVoice.cs or CaseRoute changes:
#   1. Unity: The Riddler > Export seeded voice lines   (writes Tools/seeded_lines.json)
#   2. this script                                       (renders Resources/Dialogue/Seeded/<Character>/<key>.wav)
param([string]$Root = (Split-Path -Parent $PSScriptRoot))
$lines = Join-Path $Root "Tools/seeded_lines.json"
$jobs = Join-Path $env:TEMP "riddler_seeded_jobs.json"
python (Join-Path $Root "Tools/voice_tool.py") build-seeded $lines $jobs
& (Join-Path $Root "Tools/synth_ssml.ps1") -Jobs $jobs
python (Join-Path $Root "Tools/voice_tool.py") post-seeded $lines
