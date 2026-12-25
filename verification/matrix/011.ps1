# 011 | gate G4 | EV-011: Step budget counts dispatches
$ErrorActionPreference = 'Stop'
$root = Resolve-Path (Join-Path $PSScriptRoot '..\..')
. (Join-Path $PSScriptRoot '_harness.ps1')
Invoke-Harness -Expect 'action cap','two dispatches in one turn charge twice and checkpoint'
Write-Host 'PASS EV-011: action budget charging verified' -ForegroundColor Green
exit 0
