# 027 | gate G5 | EV-027: AutomationId scoped to window
$ErrorActionPreference = 'Stop'
$root = Resolve-Path (Join-Path $PSScriptRoot '..\..')
$tool = Get-Content -Raw -LiteralPath (Join-Path $root 'Agent\DesktopTool.cs')

if ($tool -notmatch 'var root=ui\.FromHandle\(h\);') {
  Write-Host 'FAIL EV-027: DesktopTool.cs missing ui.FromHandle(h) window root' -ForegroundColor Red; exit 1
}
if ($tool -notmatch 'root\.FindAllDescendants\(c=>c\.ByAutomationId\(id\)\)') {
  Write-Host 'FAIL EV-027: DesktopTool.cs AutomationId lookup not scoped to window root' -ForegroundColor Red; exit 1
}
if ($tool -notmatch 'matches\.Length==1') {
  Write-Host 'FAIL EV-027: DesktopTool.cs missing unique-match check for AutomationId' -ForegroundColor Red; exit 1
}
Write-Host 'PASS EV-027: AutomationId lookup scoped to window handle with unique-match check' -ForegroundColor Green
exit 0