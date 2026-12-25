# 005 | gate G3 | EV-005: All tools grants once, then silent
$ErrorActionPreference = 'Stop'
$root = Resolve-Path (Join-Path $PSScriptRoot '..\..')
$out = & dotnet run --project (Join-Path $root 'verification\Verification.csproj') -c Release -f net10.0-windows10.0.19041.0 --no-build 2>&1 | Out-String
if ($LASTEXITCODE -ne 0) { Write-Host 'FAIL EV-005: harness exited nonzero' -ForegroundColor Red; exit 1 }
foreach ($p in 'PASS all tools grant is run scoped','PASS Ollama grant runs pipeline without card','PASS Codex dispatch runs script once including verification') {
  if ($out -notmatch "(?m)^$([regex]::Escape($p))\r?$") {
    Write-Host "FAIL EV-005: missing assertion: $p" -ForegroundColor Red; exit 1
  }
}
Write-Host 'PASS EV-005: run-scoped all-tools grant verified' -ForegroundColor Green
exit 0