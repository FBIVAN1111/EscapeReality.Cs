# 003 | gate G3 | EV-003: Full Auto auto-approves allowlisted command
$ErrorActionPreference = 'Stop'
$root = Resolve-Path (Join-Path $PSScriptRoot '..\..')
$policy = Get-Content -Raw -LiteralPath (Join-Path $root 'Agent\AutonomyPolicy.cs')
$cfg = Get-Content -Raw -LiteralPath (Join-Path $root 'Agent\AutonomyConfig.cs')
if ($cfg -notmatch 'ShellAllowlist = new HashSet<string>\(DefaultAllowlist') {
  Write-Host 'FAIL EV-003: AutonomyConfig.cs not wiring DefaultAllowlist into ShellAllowlist' -ForegroundColor Red; exit 1
}
if ($policy -notmatch 'ShellAllowlist\.Contains\(head\)') {
  Write-Host 'FAIL EV-003: AutonomyPolicy.cs missing ShellAllowlist.Contains check' -ForegroundColor Red; exit 1
}
$out = & dotnet run --project (Join-Path $root 'verification\Verification.csproj') -c Release -f net10.0-windows10.0.19041.0 --no-build 2>&1 | Out-String
if ($LASTEXITCODE -ne 0) { Write-Host 'FAIL EV-003: harness exited nonzero' -ForegroundColor Red; exit 1 }
if ($out -notmatch '(?m)^PASS startup and run policy checks\r?$') {
  Write-Host 'FAIL EV-003: policy SelfTest assertion missing' -ForegroundColor Red; exit 1
}
Write-Host 'PASS EV-003: shell allowlist approval wired and verified' -ForegroundColor Green
exit 0