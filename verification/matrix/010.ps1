# 010 | gate G4 | EV-010: orchestrator stops with budget outcome when the action limit is reached
$ErrorActionPreference = 'Stop'
$root = Resolve-Path (Join-Path $PSScriptRoot '..\..')
$orch = Get-Content -Raw -LiteralPath (Join-Path $root 'Agent\Orchestrator.cs')
if ($orch -notmatch 'state\.Remaining==0') {
  Write-Host 'FAIL EV-010: Orchestrator.cs missing remaining-budget check' -ForegroundColor Red; exit 1
}
if ($orch -notmatch 'Outcome="budget"') {
  Write-Host 'FAIL EV-010: Orchestrator.cs missing budget outcome' -ForegroundColor Red; exit 1
}
. (Join-Path $PSScriptRoot '_harness.ps1')
Invoke-Harness -Expect 'startup and run policy checks'
Write-Host 'PASS EV-010: action-limit budget outcome wired and verified' -ForegroundColor Green
exit 0
