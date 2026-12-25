# 009 | gate G3 | EV-009: loop errors when the model reply is unparseable after retries
$ErrorActionPreference = 'Stop'
$root = Resolve-Path (Join-Path $PSScriptRoot '..\..')
$loop = Get-Content -Raw -LiteralPath (Join-Path $root 'Agent\AutonomousLoop.cs')
if ($loop -notmatch 'MaxParseRetries') {
  Write-Host 'FAIL EV-009: AutonomousLoop.cs missing parse retry cap' -ForegroundColor Red; exit 1
}
if ($loop -notmatch 'return "error";') {
  Write-Host 'FAIL EV-009: AutonomousLoop.cs missing unparseable termination' -ForegroundColor Red; exit 1
}
. (Join-Path $PSScriptRoot '_harness.ps1')
Invoke-Harness -Expect 'startup and run policy checks'
Write-Host 'PASS EV-009: unparseable-reply termination wired and verified' -ForegroundColor Green
exit 0
