<#
  G2 gate runner.
    .\Invoke-G2.ps1                      whole matrix; stubs are expected-fail (gate = floor only)
    .\Invoke-G2.ps1 -Rows EV-021         named rows only; a stub named here MUST fail
    .\Invoke-G2.ps1 -Rows 21,22 -SkipHarness
    .\Invoke-G2.ps1 -List                show every row, status, and whether a probe exists
  Exit 0 = pass. Exit 1 = harness red, named row failed, unknown row, or below floor.
  R-013: the harness exit code decides, never the PASS lines.
  R-015: every probe runs in its own pwsh process, so a parse error or a stale
         $LASTEXITCODE can no longer be read as a pass. The harness is built once
         per run from THIS tree and its dll exported as ER_HARNESS_DLL, so a clean
         worktree with empty bin/obj needs no prior build.
  R-016: a non-stub probe that exits 0 without printing a PASS line is a fail,
         so an empty or assert-free probe cannot report green.
#>
param(
  [string[]]$Rows,
  [switch]$SkipHarness,
  [switch]$List,
  [int]$ProbeTimeoutSec = 300
)
$ErrorActionPreference='Stop'
$env:ER_HARNESS_DLL=''
$here=Split-Path -Parent $MyInvocation.MyCommand.Path
$mx=Join-Path $here '..\verification\matrix'
$cfg=Get-Content -Raw (Join-Path $here 'g2.coverage.json')|ConvertFrom-Json
$map=Get-Content -Raw (Join-Path $mx 'coverage.map.json')|ConvertFrom-Json
$tot=$map.rows.Count
$pwsh=(Get-Process -Id $PID).Path
if(-not $pwsh){$pwsh='pwsh'}

$tfm=$cfg.tfm
$proj=Join-Path $here '..\verification\Verification.csproj'
if(-not(Test-Path -LiteralPath $proj)){$proj=$cfg.harness}
if(-not(Test-Path -LiteralPath $proj)){throw 'harness project not found'}
$dll=Join-Path (Split-Path -Parent (Resolve-Path $proj)) "bin\Release\$tfm\Verification.dll"

function Norm([string]$x){
  $x=$x.Trim()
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
  "coverage=$(@($map.rows|Where-Object{$_.status -in 'covered','wired','partial'}).Count)/$tot floor=$($cfg.floor)"
  exit 0
}

$known=@($map.rows.id)
$explicit=[bool]($Rows -and $Rows.Count)
if($explicit){
  $sel=@()
  foreach($x in (($Rows -join ',') -split ',')){
    if(-not $x.Trim()){continue}
    $id=Norm $x
    if($known -notcontains $id){throw "unknown row '$x' (normalised '$id'); run -List"}
    if($sel -notcontains $id){$sel+=$id}
  }
  if(-not $sel.Count){throw 'no rows selected'}
  "selected: $($sel -join ', ')"
}else{
  $sel=$known
  "selected: all $tot rows"
}

$selFiles=@($sel|ForEach-Object{Join-Path $mx "$($_ -replace '^EV-','').ps1"}|Where-Object{Test-Path -LiteralPath $_})
$needHarness=(-not $SkipHarness) -or (@($selFiles|Where-Object{(Get-Content -Raw $_) -match 'Invoke-Harness'}).Count -gt 0)
if($needHarness){
  '---- harness build ----'
  $b=(& dotnet build $proj -c Release -f $tfm --nologo -v q 2>&1|Out-String)
  if($LASTEXITCODE){'harness build FAIL';$b -split "`n"|Select-Object -Last 20;exit 1}
  if(-not(Test-Path -LiteralPath $dll -PathType Leaf)){"harness dll missing: $dll";exit 1}
  $env:ER_HARNESS_DLL=$dll
  "harness: $dll"
}

$hardFail=@(); $ok=@(); $skip=@(); $miss=@()
$a=0
if(-not $SkipHarness){
  '---- G2a (harness) ----'
  $prev=$ErrorActionPreference; $ErrorActionPreference='Continue'
  $out=(& dotnet $env:ER_HARNESS_DLL 2>&1|Out-String)
  $a=$LASTEXITCODE; $ErrorActionPreference=$prev
  "pass-lines=$(([regex]::Matches($out,'(?m)^PASS ')).Count) exit=$a  (pass-lines informational only - R-013)"
  if($a){'G2a FAIL';$out -split "`n"|Select-Object -Last 15}
}else{'---- G2a skipped ----'}

'---- G2b (matrix) ----'
foreach($id in $sel){
  $f=Join-Path $mx "$($id -replace '^EV-','').ps1"
  if(-not(Test-Path -LiteralPath $f)){
    if($explicit){$hardFail+=$id}else{$miss+=$id}
    continue }
  $stub=(Get-Content -Raw $f) -match '#STATUS:STUB'
  if($stub -and -not $explicit){$skip+=$id;continue}
  $so=[IO.Path]::GetTempFileName(); $se=[IO.Path]::GetTempFileName()
  $code=124
  try{
    $p=Start-Process -FilePath $pwsh -ArgumentList @('-NoProfile','-File',$f) -PassThru -NoNewWindow -RedirectStandardOutput $so -RedirectStandardError $se
    if($p.WaitForExit($ProbeTimeoutSec*1000)){$code=$p.ExitCode}
    else{try{$p.Kill()}catch{}}
    $txt=[string]((Get-Content -LiteralPath $so -Raw)+(Get-Content -LiteralPath $se -Raw))
    if($txt.Trim()){ $txt.TrimEnd() -split "`n" | ForEach-Object { "  $($_.TrimEnd())" } }
    if($code -eq 0 -and $txt -notmatch '(?m)^\s*PASS '){'  no PASS line printed';$code=125}
    if($code -eq 124 -and -not $p.HasExited){'  probe killed at timeout'}
  } finally { Remove-Item -LiteralPath $so,$se -Force -ErrorAction Ignore }
  if($code){$hardFail+=$id}else{$ok+=$id}
}
$cov=if($explicit){@($map.rows|Where-Object{$_.status -in 'covered','wired','partial'}).Count}else{$ok.Count}
"ok=$($ok.Count) fail=$($hardFail.Count) skipped=$($skip.Count) missing=$($miss.Count)"
"coverage=$cov/$tot floor=$($cfg.floor)"
$hardFail|ForEach-Object{"  FAIL $_"}
if($miss.Count){"  no probe: $($miss -join ', ')"}
if($a){exit 1}
if($cov -lt $cfg.floor){'G2b FAIL - below floor';exit 1}
if($hardFail.Count){'G2b FAIL';exit 1}
if($cov -lt $tot){"G2b WARN - $($tot-$cov) rows not wired"}
'G2 PASS';exit 0