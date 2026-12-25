# 039 | gate G6 | EV-039: No profile or execution policy changes
$ErrorActionPreference = 'Stop'
$root = Resolve-Path (Join-Path $PSScriptRoot '..\..')
$hits = Get-ChildItem -LiteralPath (Join-Path $root 'Agent') -Filter '*.cs' -File |
  Select-String -Pattern '\$PROFILE|Set-ExecutionPolicy'
if ($hits) {
  Write-Host 'FAIL EV-039: found profile or execution policy mutation in Agent/' -ForegroundColor Red
  $hits | ForEach-Object { Write-Host "  $($_.Filename):$($_.LineNumber): $($_.Line.Trim())" }
  exit 1
}
$ep = Get-ExecutionPolicy
Write-Host "PASS EV-039: no profile/policy mutations in Agent/ (current ExecutionPolicy=$ep)" -ForegroundColor Green
exit 0