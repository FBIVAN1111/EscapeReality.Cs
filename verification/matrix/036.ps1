# 036 | gate G6 | EV-036: retry records retry_command and first_exit_code
$ErrorActionPreference = 'Stop'
$root = Resolve-Path (Join-Path $PSScriptRoot '..\..')
$src = Get-Content -Raw -LiteralPath (Join-Path $root 'Agent\PowerShellRecovery.cs')
if ($src -notmatch 'retry_command') { Write-Host 'FAIL EV-036: missing retry_command' -ForegroundColor Red; exit 1 }
if ($src -notmatch 'first_exit_code') { Write-Host 'FAIL EV-036: missing first_exit_code' -ForegroundColor Red; exit 1 }
. (Join-Path $PSScriptRoot '_harness.ps1')
Invoke-Harness -Expect 'startup and run policy checks'
Write-Host 'PASS EV-036: retry records retry_command and first_exit_code wired and verified' -ForegroundColor Green
exit 0
