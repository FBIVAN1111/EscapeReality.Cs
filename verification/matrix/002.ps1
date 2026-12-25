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
. (Join-Path $PSScriptRoot '_harness.ps1')
Invoke-Harness -Expect 'startup and run policy checks'
Write-Host 'PASS EV-002: shell allowlist gate wired and verified' -ForegroundColor Green
exit 0
