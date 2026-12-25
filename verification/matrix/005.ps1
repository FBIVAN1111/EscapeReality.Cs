# 005 | gate G3 | EV-005: All tools grants once, then silent
$ErrorActionPreference = 'Stop'
$root = Resolve-Path (Join-Path $PSScriptRoot '..\..')
. (Join-Path $PSScriptRoot '_harness.ps1')
Invoke-Harness -Expect 'all tools grant is run scoped','Ollama grant runs pipeline without card','Codex dispatch runs script once including verification'
Write-Host 'PASS EV-005: run-scoped all-tools grant verified' -ForegroundColor Green
exit 0
