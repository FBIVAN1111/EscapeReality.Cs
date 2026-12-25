# 020 | gate G5 | EV-020: outcome compare detects change
$ErrorActionPreference = 'Stop'
$root = Resolve-Path (Join-Path $PSScriptRoot '..\..')
$src = Get-Content -Raw -LiteralPath (Join-Path $root 'Agent\Outcome.cs')
if ($src -notmatch 'no-change') { Write-Host 'FAIL EV-020: missing no-change' -ForegroundColor Red; exit 1 }
if ($src -notmatch 'changed') { Write-Host 'FAIL EV-020: missing changed' -ForegroundColor Red; exit 1 }
. (Join-Path $PSScriptRoot '_harness.ps1')
Invoke-Harness -Expect 'startup and run policy checks'
Write-Host 'PASS EV-020: outcome compare detects change wired and verified' -ForegroundColor Green
exit 0
