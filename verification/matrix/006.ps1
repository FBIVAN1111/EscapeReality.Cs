# 006 | gate G3 | EV-006: All tools can be destructive
$ErrorActionPreference = 'Stop'
$root = Resolve-Path (Join-Path $PSScriptRoot '..\..')
$out = & dotnet run --project (Join-Path $root 'verification\Verification.csproj') -c Release -f net10.0-windows10.0.19041.0 --no-build 2>&1 | Out-String
if ($LASTEXITCODE -ne 0) { Write-Host 'FAIL EV-006: harness exited nonzero' -ForegroundColor Red; exit 1 }
foreach ($p in 'PASS destructive command reclassification','PASS destructive access off shows card','PASS destructive access on skips card') {
  if ($out -notmatch "(?m)^$([regex]::Escape($p))\r?$") {
    Write-Host "FAIL EV-006: missing assertion: $p" -ForegroundColor Red; exit 1
  }
}
Write-Host 'PASS EV-006: destructive access reclassification verified' -ForegroundColor Green
exit 0