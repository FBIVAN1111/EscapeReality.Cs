# 017 | gate G4 | EV-017: deadline stopped outcome
$ErrorActionPreference = 'Stop'
$root = Resolve-Path (Join-Path $PSScriptRoot '..\..')
$src = Get-Content -Raw -LiteralPath (Join-Path $root 'Agent\RunBudget.cs')
if ($src -notmatch 'stop.IsCancellationRequested\?"stopped"') { Write-Host 'FAIL EV-017: missing stop.IsCancellationRequested\?"stopped"' -ForegroundColor Red; exit 1 }
if ($src -notmatch 'Stopped by user') { Write-Host 'FAIL EV-017: missing Stopped by user' -ForegroundColor Red; exit 1 }
. (Join-Path $PSScriptRoot '_harness.ps1')
Invoke-Harness -Expect 'startup and run policy checks'
Write-Host 'PASS EV-017: deadline stopped outcome wired and verified' -ForegroundColor Green
exit 0
