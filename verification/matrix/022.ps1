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
$out = & dotnet run --project (Join-Path $root 'verification\Verification.csproj') -c Release -f net10.0-windows10.0.19041.0 --no-build 2>&1 | Out-String
if ($LASTEXITCODE -ne 0) { Write-Host 'FAIL EV-022: harness exited nonzero' -ForegroundColor Red; exit 1 }
if ($out -notmatch '(?m)^PASS unchanged repeated action blocked\r?$' -or $out -notmatch '(?m)^PASS changed frame rejected\r?$') {
  Write-Host 'FAIL EV-022: expected unchanged-repeat assertion missing' -ForegroundColor Red; exit 1
}
Write-Host 'PASS EV-022: unchanged frame repeat guard wired and verified' -ForegroundColor Green
exit 0