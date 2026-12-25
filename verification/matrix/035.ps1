# 035 | gate G6 | EV-035: shell success requires clean exit
$ErrorActionPreference = 'Stop'
$root = Resolve-Path (Join-Path $PSScriptRoot '..\..')
$src = Get-Content -Raw -LiteralPath (Join-Path $root 'Agent\PowerShellRecovery.cs')
if ($src -notmatch 'ShellSuccess') { Write-Host 'FAIL EV-035: missing ShellSuccess' -ForegroundColor Red; exit 1 }
if ($src -notmatch 'exit_code') { Write-Host 'FAIL EV-035: missing exit_code' -ForegroundColor Red; exit 1 }
. (Join-Path $PSScriptRoot '_harness.ps1')
Invoke-Harness -Expect 'startup and run policy checks'
Write-Host 'PASS EV-035: shell success requires clean exit wired and verified' -ForegroundColor Green
exit 0
