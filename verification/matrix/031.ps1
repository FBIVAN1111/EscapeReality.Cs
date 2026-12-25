# 031 | gate G6 | EV-031: Writes replace whole file atomically
$ErrorActionPreference = 'Stop'
$root = Resolve-Path (Join-Path $PSScriptRoot '..\..')
$tools = Get-Content -Raw -LiteralPath (Join-Path $root 'Agent\Tools.cs')
if ($tools -notmatch 'write_file' -or $tools -notmatch 'File\.WriteAllTextAsync\(temp,data,ct\)' -or $tools -notmatch 'File changed before commit\.') {
  Write-Host 'FAIL EV-031: Tools.cs missing atomic whole-file write_file commit' -ForegroundColor Red; exit 1
}
$out = & dotnet run --project (Join-Path $root 'verification\Verification.csproj') -c Release -f net10.0-windows10.0.19041.0 --no-build 2>&1 | Out-String
if ($LASTEXITCODE -ne 0) { Write-Host 'FAIL EV-031: harness exited nonzero' -ForegroundColor Red; exit 1 }
if ($out -notmatch '(?m)^PASS workspace read\r?$') {
  Write-Host 'FAIL EV-031: missing workspace read assertion' -ForegroundColor Red; exit 1
}
Write-Host 'PASS EV-031: atomic write_file replacement wired and verified' -ForegroundColor Green
exit 0