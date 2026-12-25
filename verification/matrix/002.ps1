# 002 | gate G3 | EV-002: Full Auto stops on non-allowlisted command
$ErrorActionPreference = 'Stop'
$root = Resolve-Path (Join-Path $PSScriptRoot '..\..')
$policy = Get-Content -Raw -LiteralPath (Join-Path $root 'Agent\AutonomyPolicy.cs')
$cfg = Get-Content -Raw -LiteralPath (Join-Path $root 'Agent\AutonomyConfig.cs')
if ($policy -notmatch 'if \(tier == AutonomyTier\.Shell && !PermissiveShell\)' -or $policy -notmatch 'ShellAllowlist\.Contains\(head\)') {
  Write-Host 'FAIL EV-002: AutonomyPolicy.cs missing shell allowlist gate' -ForegroundColor Red; exit 1
}
if ($cfg -notmatch 'DefaultAllowlist') {
  Write-Host 'FAIL EV-002: AutonomyConfig.cs missing DefaultAllowlist' -ForegroundColor Red; exit 1
}
$out = & dotnet run --project (Join-Path $root 'verification\Verification.csproj') -c Release -f net10.0-windows10.0.19041.0 --no-build 2>&1 | Out-String
if ($LASTEXITCODE -ne 0) { Write-Host 'FAIL EV-002: harness exited nonzero' -ForegroundColor Red; exit 1 }
if ($out -notmatch '(?m)^PASS startup and run policy checks\r?$') {
  Write-Host 'FAIL EV-002: policy SelfTest assertion missing' -ForegroundColor Red; exit 1
}
Write-Host 'PASS EV-002: shell allowlist gate wired and verified' -ForegroundColor Green
exit 0