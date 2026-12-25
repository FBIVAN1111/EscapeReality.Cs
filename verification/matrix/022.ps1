# 022 | gate G5 | EV-022: Unchanged frame blocks repeat
$ErrorActionPreference = 'Stop'
$root = Resolve-Path (Join-Path $PSScriptRoot '..\..')
$loop = Get-Content -Raw -LiteralPath (Join-Path $root 'Agent\AutonomousLoop.cs')
$toolLoop = Get-Content -Raw -LiteralPath (Join-Path $root 'Agent\ToolLoop.cs')

if ($loop -notmatch 'Outcome\.Snapshot') {
  Write-Host 'FAIL EV-022: AutonomousLoop.cs missing Outcome.Snapshot' -ForegroundColor Red; exit 1
}
if ($toolLoop -notmatch 'DesktopGuard\.Fresh\(') {
  Write-Host 'FAIL EV-022: ToolLoop.cs missing DesktopGuard.Fresh check' -ForegroundColor Red; exit 1
}
. (Join-Path $PSScriptRoot '_harness.ps1')
Invoke-Harness -Expect 'unchanged repeated action blocked','changed frame rejected'
Write-Host 'PASS EV-022: unchanged frame repeat guard wired and verified' -ForegroundColor Green
exit 0
