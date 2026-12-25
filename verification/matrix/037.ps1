# 037 | gate G6 | EV-037: Shell recovery retries once and honors replan cap
$ErrorActionPreference = 'Stop'
$root = Resolve-Path (Join-Path $PSScriptRoot '..\..')
. (Join-Path $PSScriptRoot '_harness.ps1')
Invoke-Harness -Expect 'replan cap','failed shell discards queued calls and honors replan cap'
Write-Host 'PASS EV-037: shell retry/replan cap verified' -ForegroundColor Green
exit 0
