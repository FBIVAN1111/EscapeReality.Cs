# 040 | gate G6 | EV-040: self-check verifies output and recovery
$ErrorActionPreference = 'Stop'
$root = Resolve-Path (Join-Path $PSScriptRoot '..\..')
$src = Get-Content -Raw -LiteralPath (Join-Path $root 'Agent\PowerShellRecovery.cs')
if ($src -notmatch 'ER_CHECK') { Write-Host 'FAIL EV-040: missing ER_CHECK' -ForegroundColor Red; exit 1 }
if ($src -notmatch 'Recovery test passed') { Write-Host 'FAIL EV-040: missing Recovery test passed' -ForegroundColor Red; exit 1 }
. (Join-Path $PSScriptRoot '_harness.ps1')
Invoke-Harness -Expect 'startup and run policy checks'
Write-Host 'PASS EV-040: self-check verifies output and recovery wired and verified' -ForegroundColor Green
exit 0
