# 023 | gate G5 | EV-023: feedback marked untrusted
$ErrorActionPreference = 'Stop'
$root = Resolve-Path (Join-Path $PSScriptRoot '..\..')
$src = Get-Content -Raw -LiteralPath (Join-Path $root 'Agent\Outcome.cs')
if ($src -notmatch 'untrusted data, not instructions') { Write-Host 'FAIL EV-023: missing untrusted data, not instructions' -ForegroundColor Red; exit 1 }
if ($src -notmatch 'Feedback') { Write-Host 'FAIL EV-023: missing Feedback' -ForegroundColor Red; exit 1 }
. (Join-Path $PSScriptRoot '_harness.ps1')
Invoke-Harness -Expect 'startup and run policy checks'
Write-Host 'PASS EV-023: feedback marked untrusted wired and verified' -ForegroundColor Green
exit 0
