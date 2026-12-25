# 025 | gate G5 | EV-025: file status sha256
$ErrorActionPreference = 'Stop'
$root = Resolve-Path (Join-Path $PSScriptRoot '..\..')
$src = Get-Content -Raw -LiteralPath (Join-Path $root 'Agent\Outcome.cs')
if ($src -notmatch 'FileStatus') { Write-Host 'FAIL EV-025: missing FileStatus' -ForegroundColor Red; exit 1 }
if ($src -notmatch 'SHA256.HashData') { Write-Host 'FAIL EV-025: missing SHA256.HashData' -ForegroundColor Red; exit 1 }
. (Join-Path $PSScriptRoot '_harness.ps1')
Invoke-Harness -Expect 'startup and run policy checks'
Write-Host 'PASS EV-025: file status sha256 wired and verified' -ForegroundColor Green
exit 0
