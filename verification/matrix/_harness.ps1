# Shared harness invocation for G2b matrix probes.
# Invoke-G2.ps1 builds the harness once from its own tree, exports ER_HARNESS_DLL,
# and runs each probe in a separate process. Standalone use falls back to a
# building dotnet run so a probe stays runnable on its own.
$script:MxRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$script:MxTfm  = 'net10.0-windows10.0.19041.0'

function Invoke-Harness {
  param([string[]]$Expect = @(), [switch]$PassThru)
  if ($env:ER_HARNESS_DLL) {
    if (-not (Test-Path -LiteralPath $env:ER_HARNESS_DLL -PathType Leaf)) {
      Write-Host "FAIL: harness dll missing at $env:ER_HARNESS_DLL" -ForegroundColor Red; exit 1
    }
    $out = & dotnet $env:ER_HARNESS_DLL 2>&1 | Out-String
  } else {
    Write-Host 'note: ER_HARNESS_DLL unset - building via dotnet run' -ForegroundColor DarkGray
    $out = & dotnet run --project (Join-Path $MxRoot 'verification\Verification.csproj') -c Release -f $MxTfm 2>&1 | Out-String
  }
  if ($LASTEXITCODE -ne 0) {
    Write-Host "FAIL: harness exited $LASTEXITCODE" -ForegroundColor Red
    ($out -split "`n" | Select-Object -Last 15) | ForEach-Object { Write-Host "  $_" }
    exit 1
  }
  if (-not $out.Trim()) { Write-Host 'FAIL: harness produced no output' -ForegroundColor Red; exit 1 }
  foreach ($e in $Expect) {
    if ($out -notmatch "(?m)^PASS $([regex]::Escape($e))\r?$") {
      Write-Host "FAIL: missing assertion: PASS $e" -ForegroundColor Red; exit 1
    }
  }
  if ($PassThru) { return $out }
}