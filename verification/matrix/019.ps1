# 019 | gate G5 | EV-019: 60 s window-switch window
$ErrorActionPreference = 'Stop'
$root = Resolve-Path (Join-Path $PSScriptRoot '..\..')
. (Join-Path $PSScriptRoot '_harness.ps1')
Invoke-Harness -Expect 'expired frame rejected'
Write-Host 'PASS EV-019: 60 s frame expiry verified' -ForegroundColor Green
exit 0
