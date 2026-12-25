<#
  G2 gate runner.
    .\Invoke-G2.ps1                      whole matrix; stubs are expected-fail (gate = floor only)
    .\Invoke-G2.ps1 -Rows EV-021         named rows only; a stub named here MUST fail
    .\Invoke-G2.ps1 -Rows 21,22 -SkipHarness
    .\Invoke-G2.ps1 -List                show every row, status, and whether a probe exists
  Exit 0 = pass. Exit 1 = harness red, named row failed, unknown row, or below floor.
  R-013: the harness exit code decides, never the PASS lines.
#>
param(
  [string[]]$Rows,
  [switch]$SkipHarness,
  [switch]$List
)
$here=Split-Path -Parent $MyInvocation.MyCommand.Path
$mx=Join-Path $here '..\verification\matrix'
$cfg=Get-Content -Raw (Join-Path $here 'g2.coverage.json')|ConvertFrom-Json
$map=Get-Content -Raw (Join-Path $mx 'coverage.map.json')|ConvertFrom-Json
$cov=@($map.rows|Where-Object{$_.status -in 'covered','wired','partial'}).Count
$tot=$map.rows.Count

function Norm([string]$x){
  $d=($x -replace '[^0-9]','')
  if(-not $d){throw "unparseable row: '$x'"}
  'EV-{0:000}' -f [int]$d
}

if($List){
  "{0,-8} {1,-6} {2,-14} {3}" -f 'ROW','GATE','STATUS','PROBE'
  foreach($r in $map.rows){
    $p=Join-Path $mx "$($r.id -replace '^EV-','').ps1"
    "{0,-8} {1,-6} {2,-14} {3}" -f $r.id,$r.gate,$r.status,$(if(Test-Path -LiteralPath $p){'yes'}else{'-'})
  }
  "coverage=$cov/$tot floor=$($cfg.floor)"
  exit 0
}

$known=@($map.rows.id)
$explicit=[bool]($Rows -and $Rows.Count)
if($explicit){
  $sel=@()
  foreach($x in $Rows){
    $id=Norm $x
    if($known -notcontains $id){throw "unknown row '$x' (normalised '$id'); run -List"}
    if($sel -notcontains $id){$sel+=$id}
  }
  "selected: $($sel -join ', ')"
}else{
  $sel=$known
  "selected: all $tot rows"
}

$hardFail=@(); $warn=@(); $ok=@(); $skip=@(); $miss=@()
$a=0
if(-not $SkipHarness){
  "---- G2a (harness) ----"
  $prev=$ErrorActionPreference; $ErrorActionPreference='Continue'
  $out=(& dotnet run --project $cfg.harness -c Release -f $cfg.tfm 2>&1|Out-String)
  $a=$LASTEXITCODE; $ErrorActionPreference=$prev
  "pass-lines=$(([regex]::Matches($out,'(?m)^PASS ')).Count) exit=$a  (pass-lines informational only - R-013)"
  if($a){"G2a FAIL"; $out -split "`n"|Select-Object -Last 15}
}else{"---- G2a skipped ----"}

"---- G2b (matrix) ----"
foreach($id in $sel){
  $f=Join-Path $mx "$($id -replace '^EV-','').ps1"
  if(-not(Test-Path -LiteralPath $f)){
    if($explicit){$hardFail+=$id}else{$miss+=$id}
    continue }
  $stub=(Get-Content -Raw $f) -match '#STATUS:STUB'
  if($stub -and -not $explicit){$skip+=$id;continue}
  & $f
  if($LASTEXITCODE){if($stub){$hardFail+=$id}else{$hardFail+=$id}}else{$ok+=$id}
}
if(-not $explicit){ $cov = $ok.Count }
"ok=$($ok.Count) fail=$($hardFail.Count) skipped=$($skip.Count) missing=$($miss.Count)"
"coverage=$cov/$tot floor=$($cfg.floor)"
$hardFail|ForEach-Object{"  FAIL $_"}
if($miss.Count){"  no probe: $($miss -join ', ')"}
if($a){exit 1}
if($cov -lt $cfg.floor){"G2b FAIL - below floor";exit 1}
if($hardFail.Count){"G2b FAIL";exit 1}
if($cov -lt $tot){"G2b WARN - $($tot-$cov) rows not wired"}
"G2 PASS";exit 0
