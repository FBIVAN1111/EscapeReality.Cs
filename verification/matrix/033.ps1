# 033 | gate G6 | EV-033: self-check goal recognition
$ErrorActionPreference = 'Stop'
$root = Resolve-Path (Join-Path $PSScriptRoot '..\..')
$src = Get-Content -Raw -LiteralPath (Join-Path $root 'Agent\PowerShellRecovery.cs')
if ($src -notmatch 'IsSelfCheck') { Write-Host 'FAIL EV-033: missing IsSelfCheck' -ForegroundColor Red; exit 1 }
if ($src -notmatch 'fix itself') { Write-Host 'FAIL EV-033: missing self-repair regex' -ForegroundColor Red; exit 1 }
. (Join-Path $PSScriptRoot '_harness.ps1')
Invoke-Harness -Expect 'startup and run policy checks'
Write-Host 'PASS EV-033: self-check goal recognition wired and verified' -ForegroundColor Green
exit 0
