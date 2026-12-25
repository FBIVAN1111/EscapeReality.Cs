# 024 | gate G5 | EV-024: 256-char text cap
$ErrorActionPreference = 'Stop'
$root = Resolve-Path (Join-Path $PSScriptRoot '..\..')
$loop = Get-Content -Raw -LiteralPath (Join-Path $root 'Agent\AutonomousLoop.cs')
$tool = Get-Content -Raw -LiteralPath (Join-Path $root 'Agent\DesktopTool.cs')
$guard = Get-Content -Raw -LiteralPath (Join-Path $root 'Agent\DesktopGuard.cs')

if ($loop -notmatch 'DesktopGuard\.Local\(') {
  Write-Host 'FAIL EV-024: AutonomousLoop.cs missing DesktopGuard.Local call' -ForegroundColor Red; exit 1
}
if ($tool -notmatch 'Keyboard\(s\.operation,\s*s\.value\)') {
  Write-Host 'FAIL EV-024: DesktopTool.cs missing Keyboard(s.operation, s.value) call' -ForegroundColor Red; exit 1
}
if ($guard -notmatch 'value\.Length is >0 and <=256') {
  Write-Host 'FAIL EV-024: DesktopGuard.cs missing 256-char cap' -ForegroundColor Red; exit 1
}
$out = & dotnet run --project (Join-Path $root 'verification\Verification.csproj') -c Release -f net10.0-windows10.0.19041.0 --no-build 2>&1 | Out-String
if ($LASTEXITCODE -ne 0) { Write-Host 'FAIL EV-024: harness exited nonzero' -ForegroundColor Red; exit 1 }
if ($out -notmatch '(?m)^PASS 257 characters blocked\r?$') {
  Write-Host 'FAIL EV-024: expected 257-char rejection assertion missing' -ForegroundColor Red; exit 1
}
Write-Host 'PASS EV-024: 256-char text cap wired and verified' -ForegroundColor Green
exit 0