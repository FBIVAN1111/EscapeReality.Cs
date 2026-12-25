# 019 | gate G5 | EV-019: 60 s window-switch window
$ErrorActionPreference = 'Stop'
$root = Resolve-Path (Join-Path $PSScriptRoot '..\..')
$out = & dotnet run --project (Join-Path $root 'verification\Verification.csproj') -c Release -f net10.0-windows10.0.19041.0 --no-build 2>&1 | Out-String
if ($LASTEXITCODE -ne 0) { Write-Host 'FAIL EV-019: harness exited nonzero' -ForegroundColor Red; exit 1 }
if ($out -notmatch '(?m)^PASS expired frame rejected\r?$') {
  Write-Host 'FAIL EV-019: missing expired frame rejection assertion' -ForegroundColor Red; exit 1
}
Write-Host 'PASS EV-019: 60 s frame expiry verified' -ForegroundColor Green
exit 0