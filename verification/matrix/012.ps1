# 012 | gate G4 | EV-012: action budget spent message
$ErrorActionPreference = 'Stop'
$root = Resolve-Path (Join-Path $PSScriptRoot '..\..')
$src = Get-Content -Raw -LiteralPath (Join-Path $root 'Agent\RunBudget.cs')
if ($src -notmatch 'Action budget spent') { Write-Host 'FAIL EV-012: missing Action budget spent' -ForegroundColor Red; exit 1 }
if ($src -notmatch 'Review the transcript') { Write-Host 'FAIL EV-012: missing Review the transcript' -ForegroundColor Red; exit 1 }
. (Join-Path $PSScriptRoot '_harness.ps1')
Invoke-Harness -Expect 'startup and run policy checks'
Write-Host 'PASS EV-012: action budget spent message wired and verified' -ForegroundColor Green
exit 0
