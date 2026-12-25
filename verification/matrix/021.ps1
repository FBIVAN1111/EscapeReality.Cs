# 021 | gate G5 | EV-021: Foreground change blocks input
$ErrorActionPreference = 'Stop'
$root = Resolve-Path (Join-Path $PSScriptRoot '..\..')
$loop = Get-Content -Raw -LiteralPath (Join-Path $root 'Agent\AutonomousLoop.cs')
$tool = Get-Content -Raw -LiteralPath (Join-Path $root 'Agent\DesktopTool.cs')
$guard = Get-Content -Raw -LiteralPath (Join-Path $root 'Agent\DesktopGuard.cs')

if ($loop -notmatch 'DesktopGuard\.Frame\(target,\s*DesktopGuard\.Identify\(GetForegroundWindow\(\)\)') {
  Write-Host 'FAIL EV-021: AutonomousLoop.cs missing foreground Frame/Identify check' -ForegroundColor Red; exit 1
}
if ($tool -notmatch 'Ready\(t,\s*ct\)' -or $guard -notmatch 'Identify\(GetForegroundWindow\(\)\)==target') {
  Write-Host 'FAIL EV-021: DesktopTool/DesktopGuard missing foreground Ready check' -ForegroundColor Red; exit 1
}
$out = & dotnet run --project (Join-Path $root 'verification\Verification.csproj') -c Release -f net10.0-windows10.0.19041.0 --no-build 2>&1 | Out-String
if ($LASTEXITCODE -ne 0) { Write-Host 'FAIL EV-021: harness exited nonzero' -ForegroundColor Red; exit 1 }
if ($out -notmatch '(?m)^PASS focus change rejected\r?$' -or $out -notmatch '(?m)^PASS window identity changed\r?$') {
  Write-Host 'FAIL EV-021: expected focus/identity rejection assertion missing' -ForegroundColor Red; exit 1
}
Write-Host 'PASS EV-021: foreground change check wired and verified' -ForegroundColor Green
exit 0