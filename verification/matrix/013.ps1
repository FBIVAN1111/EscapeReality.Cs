# 013 | gate G4 | EV-013: wall clock spent message
$ErrorActionPreference = 'Stop'
$root = Resolve-Path (Join-Path $PSScriptRoot '..\..')
$src = Get-Content -Raw -LiteralPath (Join-Path $root 'Agent\RunBudget.cs')
if ($src -notmatch 'Wall clock spent') { Write-Host 'FAIL EV-013: missing Wall clock spent' -ForegroundColor Red; exit 1 }
if ($src -notmatch 'Review the transcript') { Write-Host 'FAIL EV-013: missing Review the transcript' -ForegroundColor Red; exit 1 }
. (Join-Path $PSScriptRoot '_harness.ps1')
Invoke-Harness -Expect 'startup and run policy checks'
Write-Host 'PASS EV-013: wall clock spent message wired and verified' -ForegroundColor Green
exit 0
