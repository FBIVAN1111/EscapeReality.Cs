# 029 | gate G5 | EV-029: Multi-file edit saves all originals first
$ErrorActionPreference = 'Stop'
$root = Resolve-Path (Join-Path $PSScriptRoot '..\..')
$reg = Get-Content -Raw -LiteralPath (Join-Path $root 'Agent\ToolRegistry.cs')

$copyIdx = $reg.IndexOf('File.Copy(target,backup);')
$manifestIdx = $reg.IndexOf('File.WriteAllText(Path.Combine(folder,"manifest.json")')
$editIdx = $reg.IndexOf('await tools.Execute("edit_file",args,false,ct);')

if ($copyIdx -lt 0 -or $manifestIdx -lt 0 -or $editIdx -lt 0) {
  Write-Host 'FAIL EV-029: expected backup, manifest, or edit_file call missing in ToolRegistry.cs' -ForegroundColor Red; exit 1
}
if (-not ($copyIdx -lt $manifestIdx -and $manifestIdx -lt $editIdx)) {
  Write-Host 'FAIL EV-029: backups/manifest do not precede edit_file loop' -ForegroundColor Red; exit 1
}
if ($reg -notmatch 'Outcome\.FileStatus\(backup\)!=originals\[target\]') {
  Write-Host 'FAIL EV-029: snapshot hash verification missing before apply' -ForegroundColor Red; exit 1
}
Write-Host 'PASS EV-029: all originals backed up, hash-verified, and manifested before edits' -ForegroundColor Green
exit 0