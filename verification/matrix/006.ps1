# 006 | gate G3 | EV-006: All tools can be destructive
$ErrorActionPreference = 'Stop'
$root = Resolve-Path (Join-Path $PSScriptRoot '..\..')
. (Join-Path $PSScriptRoot '_harness.ps1')
Invoke-Harness -Expect 'destructive command reclassification','destructive access off shows card','destructive access on skips card'
Write-Host 'PASS EV-006: destructive access reclassification verified' -ForegroundColor Green
exit 0
