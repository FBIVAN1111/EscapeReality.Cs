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
. (Join-Path $PSScriptRoot '_harness.ps1')
Invoke-Harness -Expect 'focus change rejected','window identity changed'
Write-Host 'PASS EV-021: foreground change check wired and verified' -ForegroundColor Green
exit 0
