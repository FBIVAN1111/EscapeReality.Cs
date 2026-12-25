# 011 | gate G4 | EV-011: Step budget counts dispatches
$ErrorActionPreference = 'Stop'
$root = Resolve-Path (Join-Path $PSScriptRoot '..\..')
$out = & dotnet run --project (Join-Path $root 'verification\Verification.csproj') -c Release -f net10.0-windows10.0.19041.0 --no-build 2>&1 | Out-String
if ($LASTEXITCODE -ne 0) { Write-Host 'FAIL EV-011: harness exited nonzero' -ForegroundColor Red; exit 1 }
foreach ($p in 'PASS action cap','PASS two dispatches in one turn charge twice and checkpoint') {
  if ($out -notmatch "(?m)^$([regex]::Escape($p))\r?$") {
    Write-Host "FAIL EV-011: missing assertion: $p" -ForegroundColor Red; exit 1
  }
}
Write-Host 'PASS EV-011: action budget charging verified' -ForegroundColor Green
exit 0