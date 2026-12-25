# 030 | gate G5 | EV-030: Failed edit leaves earlier writes and reports snapshots
$ErrorActionPreference = 'Stop'
$root = Resolve-Path (Join-Path $PSScriptRoot '..\..')
$reg = Get-Content -Raw -LiteralPath (Join-Path $root 'Agent\ToolRegistry.cs')

if ($reg -notmatch 'applied\.Add\(target\);') {
  Write-Host 'FAIL EV-030: ToolRegistry.cs does not track applied files' -ForegroundColor Red; exit 1
}
if ($reg -notmatch 'Patch stopped after \{applied\.Count\} files\. Original snapshots: \{folder\}\.') {
  Write-Host 'FAIL EV-030: failure message missing partial-apply count or snapshot folder' -ForegroundColor Red; exit 1
}
Write-Host 'PASS EV-030: partial failure reports applied count and snapshot folder (no silent rollback)' -ForegroundColor Green
exit 0