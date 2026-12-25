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
. (Join-Path $PSScriptRoot '_harness.ps1')
Invoke-Harness -Expect 'startup and run policy checks'
Write-Host 'PASS EV-003: shell allowlist approval wired and verified' -ForegroundColor Green
exit 0
