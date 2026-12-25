# 018 | gate G4 | EV-018: deadline error outcome
$ErrorActionPreference = 'Stop'
$root = Resolve-Path (Join-Path $PSScriptRoot '..\..')
$src = Get-Content -Raw -LiteralPath (Join-Path $root 'Agent\RunBudget.cs')
if ($src -notmatch ':"error"') { Write-Host 'FAIL EV-018: missing :"error"' -ForegroundColor Red; exit 1 }
if ($src -notmatch 'Provider request timed out') { Write-Host 'FAIL EV-018: missing Provider request timed out' -ForegroundColor Red; exit 1 }
. (Join-Path $PSScriptRoot '_harness.ps1')
Invoke-Harness -Expect 'startup and run policy checks'
Write-Host 'PASS EV-018: deadline error outcome wired and verified' -ForegroundColor Green
exit 0
