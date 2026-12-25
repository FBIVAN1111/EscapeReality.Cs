# 037 | gate G6 | EV-037: Shell recovery retries once and honors replan cap
$ErrorActionPreference = 'Stop'
$root = Resolve-Path (Join-Path $PSScriptRoot '..\..')
$out = & dotnet run --project (Join-Path $root 'verification\Verification.csproj') -c Release -f net10.0-windows10.0.19041.0 --no-build 2>&1 | Out-String
if ($LASTEXITCODE -ne 0) { Write-Host 'FAIL EV-037: harness exited nonzero' -ForegroundColor Red; exit 1 }
foreach ($p in 'PASS replan cap','PASS failed shell discards queued calls and honors replan cap') {
  if ($out -notmatch "(?m)^$([regex]::Escape($p))\r?$") {
    Write-Host "FAIL EV-037: missing assertion: $p" -ForegroundColor Red; exit 1
  }
}
Write-Host 'PASS EV-037: shell retry/replan cap verified' -ForegroundColor Green
exit 0