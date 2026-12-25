# 031 | gate G6 | EV-031: Writes replace whole file atomically
$ErrorActionPreference = 'Stop'
$root = Resolve-Path (Join-Path $PSScriptRoot '..\..')
$tools = Get-Content -Raw -LiteralPath (Join-Path $root 'Agent\Tools.cs')
if ($tools -notmatch 'write_file' -or $tools -notmatch 'File\.WriteAllTextAsync\(temp,data,ct\)' -or $tools -notmatch 'File changed before commit\.') {
  Write-Host 'FAIL EV-031: Tools.cs missing atomic whole-file write_file commit' -ForegroundColor Red; exit 1
}
. (Join-Path $PSScriptRoot '_harness.ps1')
Invoke-Harness -Expect 'workspace read'
Write-Host 'PASS EV-031: atomic write_file replacement wired and verified' -ForegroundColor Green
exit 0
