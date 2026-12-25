# 032 | gate G6 | EV-032: edit_file requires unique match
$ErrorActionPreference = 'Stop'
$root = Resolve-Path (Join-Path $PSScriptRoot '..\..')
$tools = Get-Content -Raw -LiteralPath (Join-Path $root 'Agent\Tools.cs')
$reg = Get-Content -Raw -LiteralPath (Join-Path $root 'Agent\ToolRegistry.cs')
if ($tools -notmatch 'IndexOf\(old,StringComparison\.Ordinal\)!=text\.LastIndexOf\(old,StringComparison\.Ordinal\)') {
  Write-Host 'FAIL EV-032: Tools.cs missing unique-match check for edit_file' -ForegroundColor Red; exit 1
}
if ($reg -notmatch 'IndexOf\(change\.old_text,StringComparison\.Ordinal\)!=text\.LastIndexOf\(change\.old_text,StringComparison\.Ordinal\)') {
  Write-Host 'FAIL EV-032: ToolRegistry.cs missing unique-match check for multi-edit' -ForegroundColor Red; exit 1
}
Write-Host 'PASS EV-032: unique-match edit guard wired and verified' -ForegroundColor Green
exit 0