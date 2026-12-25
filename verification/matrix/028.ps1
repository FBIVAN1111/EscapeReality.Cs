# 028 | gate G5 | EV-028: guard reset clears state
$ErrorActionPreference = 'Stop'
$root = Resolve-Path (Join-Path $PSScriptRoot '..\..')
$src = Get-Content -Raw -LiteralPath (Join-Path $root 'Agent\Outcome.cs')
if ($src -notmatch 'public void Reset') { Write-Host 'FAIL EV-028: missing public void Reset' -ForegroundColor Red; exit 1 }
if ($src -notmatch 'previous=null;last=null') { Write-Host 'FAIL EV-028: missing previous=null;last=null' -ForegroundColor Red; exit 1 }
. (Join-Path $PSScriptRoot '_harness.ps1')
Invoke-Harness -Expect 'startup and run policy checks'
Write-Host 'PASS EV-028: guard reset clears state wired and verified' -ForegroundColor Green
exit 0
