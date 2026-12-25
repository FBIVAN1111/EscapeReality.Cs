# 026 | gate G5 | EV-026: Only listed shortcuts (blocks Ctrl+V)
$ErrorActionPreference = 'Stop'
$root = Resolve-Path (Join-Path $PSScriptRoot '..\..')
$loop = Get-Content -Raw -LiteralPath (Join-Path $root 'Agent\AutonomousLoop.cs')
$tool = Get-Content -Raw -LiteralPath (Join-Path $root 'Agent\DesktopTool.cs')
$guard = Get-Content -Raw -LiteralPath (Join-Path $root 'Agent\DesktopGuard.cs')

if ($loop -notmatch 'DesktopGuard\.Local\(') {
  Write-Host 'FAIL EV-026: AutonomousLoop.cs missing DesktopGuard.Local call' -ForegroundColor Red; exit 1
}
if ($tool -notmatch 'Keyboard\(s\.operation,\s*s\.value\)') {
  Write-Host 'FAIL EV-026: DesktopTool.cs missing Keyboard(s.operation, s.value) call' -ForegroundColor Red; exit 1
}
if ($guard -notmatch 'value is \("ctrl\+a" or "ctrl\+c" or "left" or "right" or "home" or "end"\)') {
  Write-Host 'FAIL EV-026: DesktopGuard.cs shortcut allowlist changed unexpectedly' -ForegroundColor Red; exit 1
}
. (Join-Path $PSScriptRoot '_harness.ps1')
Invoke-Harness -Expect 'unsupported shortcut blocked'
Write-Host 'PASS EV-026: shortcut allowlist wired and verified' -ForegroundColor Green
exit 0
