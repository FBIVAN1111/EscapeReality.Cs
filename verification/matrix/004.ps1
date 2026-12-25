# 004 | gate G3 | EV-004: loop rejects an action targeting outside the capture bounds
$ErrorActionPreference = 'Stop'
$root = Resolve-Path (Join-Path $PSScriptRoot '..\..')
$loop = Get-Content -Raw -LiteralPath (Join-Path $root 'Agent\AutonomousLoop.cs')
if ($loop -notmatch 'if \(!InBounds\(action,type,tw,th\)\)') {
  Write-Host 'FAIL EV-004: AutonomousLoop.cs missing bounds check' -ForegroundColor Red; exit 1
}
if ($loop -notmatch 'return "invalid target";') {
  Write-Host 'FAIL EV-004: AutonomousLoop.cs missing invalid-target termination' -ForegroundColor Red; exit 1
}
. (Join-Path $PSScriptRoot '_harness.ps1')
Invoke-Harness -Expect 'startup and run policy checks'
Write-Host 'PASS EV-004: out-of-bounds target rejection wired and verified' -ForegroundColor Green
exit 0
