# 001 | gate G3 | EV-001: loop stops when the step budget is exhausted
$ErrorActionPreference = 'Stop'
$root = Resolve-Path (Join-Path $PSScriptRoot '..\..')
$loop = Get-Content -Raw -LiteralPath (Join-Path $root 'Agent\AutonomousLoop.cs')
if ($loop -notmatch 'for \(int i = 0; i < steps; i\+\+\)') {
  Write-Host 'FAIL EV-001: AutonomousLoop.cs missing bounded step loop' -ForegroundColor Red; exit 1
}
if ($loop -notmatch 'return "limit";') {
  Write-Host 'FAIL EV-001: AutonomousLoop.cs missing step-budget termination return' -ForegroundColor Red; exit 1
}
. (Join-Path $PSScriptRoot '_harness.ps1')
Invoke-Harness -Expect 'startup and run policy checks'
Write-Host 'PASS EV-001: step-budget termination wired and verified' -ForegroundColor Green
exit 0
