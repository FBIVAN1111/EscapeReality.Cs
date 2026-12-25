param()
$ErrorActionPreference = "Stop"
$ProjDir = Split-Path $PSScriptRoot -Parent
$root = Join-Path $env:LOCALAPPDATA "EscapeReality\backups"
if (-not (Test-Path $root)) { throw "no backups found" }
$latest = Get-ChildItem $root -Directory | Sort-Object Name -Descending | Select-Object -First 1
if (-not $latest) { throw "no backups found" }
$man = Join-Path $latest.FullName "manifest.json"
if (-not (Test-Path $man)) { throw "backup has no manifest" }
foreach ($line in Get-Content $man) {
  if ($line.Length -lt 67) { continue }
  $rel = $line.Substring(66)
  $src = Join-Path $latest.FullName $rel
  $dst = Join-Path $ProjDir $rel
  if (Test-Path $src) {
    New-Item -ItemType Directory -Force (Split-Path $dst) | Out-Null
    Copy-Item $src $dst -Force
  }
}
$added = Join-Path $latest.FullName "added.txt"
if (Test-Path $added) {
  foreach ($rel in Get-Content $added) {
    if (-not $rel) { continue }
    $p = Join-Path $ProjDir $rel
    if (Test-Path $p) { Remove-Item $p -Force }
  }
}
Write-Host "restored $($latest.Name) - manifest driven, nothing else touched" -ForegroundColor Green
