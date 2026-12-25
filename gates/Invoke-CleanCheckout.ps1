# Clean-checkout acceptance for the G2 gate (R-015).
# Runs the whole gate in a throwaway detached worktree with no bin/obj, so a gate
# that silently depends on a warm build fails here instead of in CI.
param(
  [string]$Path = (Join-Path ([IO.Path]::GetTempPath()) ("g2-clean-" + [guid]::NewGuid().ToString('N').Substring(0,8)))
)
$ErrorActionPreference='Stop'
$main=Split-Path -Parent (Split-Path -Parent $MyInvocation.MyCommand.Path)
Push-Location $main
try{
  if(Test-Path -LiteralPath $Path){ git worktree remove --force $Path 2>$null | Out-Null }
  git worktree add --detach $Path HEAD | Out-Null
  if($LASTEXITCODE){throw 'worktree add failed'}
  Push-Location $Path
  try{ .\gates\Invoke-G2.ps1; $code=$LASTEXITCODE }
  finally{ Pop-Location }
  "clean-checkout exit=$code"
  exit $code
} finally {
  Pop-Location
  git worktree remove --force $Path 2>$null | Out-Null
}