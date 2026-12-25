# 014 | gate G4 | EV-014: consecutive failure stop
$ErrorActionPreference = 'Stop'
$root = Resolve-Path (Join-Path $PSScriptRoot '..\..')
$src = Get-Content -Raw -LiteralPath (Join-Path $root 'Agent\RunBudget.cs')
if ($src -notmatch 'consecutive failures. Stopping') { Write-Host 'FAIL EV-014: missing consecutive failures. Stopping' -ForegroundColor Red; exit 1 }
if ($src -notmatch 'MaxConsecutiveFailures') { Write-Host 'FAIL EV-014: missing MaxConsecutiveFailures' -ForegroundColor Red; exit 1 }
. (Join-Path $PSScriptRoot '_harness.ps1')
Invoke-Harness -Expect 'startup and run policy checks'
Write-Host 'PASS EV-014: consecutive failure stop wired and verified' -ForegroundColor Green
exit 0
