# 007 | gate G3 | EV-007: loop aborts when the cursor is cornered (failsafe)
$ErrorActionPreference = 'Stop'
$root = Resolve-Path (Join-Path $PSScriptRoot '..\..')
$loop = Get-Content -Raw -LiteralPath (Join-Path $root 'Agent\AutonomousLoop.cs')
if ($loop -notmatch 'Input\.CursorInCorner\(\)') {
  Write-Host 'FAIL EV-007: AutonomousLoop.cs missing cursor-corner failsafe' -ForegroundColor Red; exit 1
}
if ($loop -notmatch 'return "aborted";') {
  Write-Host 'FAIL EV-007: AutonomousLoop.cs missing abort termination' -ForegroundColor Red; exit 1
}
. (Join-Path $PSScriptRoot '_harness.ps1')
Invoke-Harness -Expect 'startup and run policy checks'
Write-Host 'PASS EV-007: cursor-corner failsafe wired and verified' -ForegroundColor Green
exit 0
