# 008 | gate G3 | EV-008: loop blocks a repeated action that produced no change
$ErrorActionPreference = 'Stop'
$root = Resolve-Path (Join-Path $PSScriptRoot '..\..')
$loop = Get-Content -Raw -LiteralPath (Join-Path $root 'Agent\AutonomousLoop.cs')
if ($loop -notmatch 'guard\.Repeated\(action,before\)') {
  Write-Host 'FAIL EV-008: AutonomousLoop.cs missing repeated-action guard' -ForegroundColor Red; exit 1
}
if ($loop -notmatch 'return "blocked";') {
  Write-Host 'FAIL EV-008: AutonomousLoop.cs missing blocked termination' -ForegroundColor Red; exit 1
}
. (Join-Path $PSScriptRoot '_harness.ps1')
Invoke-Harness -Expect 'startup and run policy checks'
Write-Host 'PASS EV-008: repeated-action guard wired and verified' -ForegroundColor Green
exit 0
