# 016 | gate G4 | EV-016: deadline budget outcome
$ErrorActionPreference = 'Stop'
$root = Resolve-Path (Join-Path $PSScriptRoot '..\..')
$src = Get-Content -Raw -LiteralPath (Join-Path $root 'Agent\RunBudget.cs')
if ($src -notmatch 'linked.IsCancellationRequested\?"budget"') { Write-Host 'FAIL EV-016: missing linked.IsCancellationRequested\?"budget"' -ForegroundColor Red; exit 1 }
if ($src -notmatch 'Budget exhausted. Wall-clock limit reached') { Write-Host 'FAIL EV-016: missing Budget exhausted. Wall-clock limit reached' -ForegroundColor Red; exit 1 }
. (Join-Path $PSScriptRoot '_harness.ps1')
Invoke-Harness -Expect 'startup and run policy checks'
Write-Host 'PASS EV-016: deadline budget outcome wired and verified' -ForegroundColor Green
exit 0
