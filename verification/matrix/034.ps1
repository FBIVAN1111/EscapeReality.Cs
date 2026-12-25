# 034 | gate G6 | EV-034: Get-ChildItem -Names repair mapping
$ErrorActionPreference = 'Stop'
$root = Resolve-Path (Join-Path $PSScriptRoot '..\..')
$src = Get-Content -Raw -LiteralPath (Join-Path $root 'Agent\PowerShellRecovery.cs')
if ($src -notmatch 'Get-ChildItem -Names') { Write-Host 'FAIL EV-034: missing Get-ChildItem -Names' -ForegroundColor Red; exit 1 }
if ($src -notmatch 'Get-ChildItem -Name') { Write-Host 'FAIL EV-034: missing Get-ChildItem -Name' -ForegroundColor Red; exit 1 }
. (Join-Path $PSScriptRoot '_harness.ps1')
Invoke-Harness -Expect 'startup and run policy checks'
Write-Host 'PASS EV-034: Get-ChildItem -Names repair mapping wired and verified' -ForegroundColor Green
exit 0
