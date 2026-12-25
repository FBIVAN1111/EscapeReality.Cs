# 015 | gate G4 | EV-015: replan budget spent message
$ErrorActionPreference = 'Stop'
$root = Resolve-Path (Join-Path $PSScriptRoot '..\..')
$src = Get-Content -Raw -LiteralPath (Join-Path $root 'Agent\RunBudget.cs')
if ($src -notmatch 'Replan budget spent') { Write-Host 'FAIL EV-015: missing Replan budget spent' -ForegroundColor Red; exit 1 }
if ($src -notmatch 'MaxReplans') { Write-Host 'FAIL EV-015: missing MaxReplans' -ForegroundColor Red; exit 1 }
. (Join-Path $PSScriptRoot '_harness.ps1')
Invoke-Harness -Expect 'startup and run policy checks'
Write-Host 'PASS EV-015: replan budget spent message wired and verified' -ForegroundColor Green
exit 0
