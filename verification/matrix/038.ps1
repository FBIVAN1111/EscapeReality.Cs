# 038 | gate G6 | EV-038: Unrecovered shell error stops run
$ErrorActionPreference = 'Stop'
$root = Resolve-Path (Join-Path $PSScriptRoot '..\..')
. (Join-Path $PSScriptRoot '_harness.ps1')
Invoke-Harness -Expect 'nonzero exit retains output','failure cap across replans','failed shell discards queued calls and honors replan cap'
Write-Host 'PASS EV-038: unrecovered shell error termination verified' -ForegroundColor Green
exit 0
