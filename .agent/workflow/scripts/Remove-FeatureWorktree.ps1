<#
.SYNOPSIS
  Removes a feature worktree after its PR merged. Optional: delete the local branch, drop the feature's PostgreSQL
  databases (wsa_catalog_<key>, wsa_test_<key>_*), archive FEATURE_DIR. Asks nothing; the caller confirms first.
#>
[CmdletBinding(SupportsShouldProcess, ConfirmImpact = 'High')]
param(
    [Parameter(Mandatory)][ValidatePattern('^wsa-\d{2}-[a-z0-9-]+$')][string]$Branch,
    [switch]$DeleteBranch,
    [switch]$DropDatabases,
    [switch]$KeepFeatureDir
)
#Requires -Version 7.2
Import-Module (Join-Path $PSScriptRoot 'WorkflowLib.psm1') -Force
$ErrorActionPreference = 'Stop'

$cfg = Get-WfConfig
$root = Get-MainRepoRoot -From $PSScriptRoot
$wt = Join-Path $root (Join-Path $cfg.worktree_root $Branch)
$fd = Join-Path $root (Join-Path $cfg.feature_dir_root $Branch)
$done = [ordered]@{ branch = $Branch; worktree_removed = $false; branch_deleted = $false; databases_dropped = @(); feature_dir = 'kept' }

if ((Test-Path $wt) -and $PSCmdlet.ShouldProcess($wt, 'git worktree remove')) {
    $dirty = git -C $wt status --porcelain
    if ($dirty) { throw "Worktree $wt has uncommitted changes; commit or discard them first." }
    git -C $root worktree remove $wt; $done.worktree_removed = $true
}
if ($DeleteBranch -and $PSCmdlet.ShouldProcess($Branch, 'git branch -d')) {
    git -C $root branch -d $Branch; $done.branch_deleted = ($LASTEXITCODE -eq 0)
}
if ($DropDatabases -and (Test-Path (Join-Path $fd 'workflow.json'))) {
    $wf = Read-WfJson (Join-Path $fd 'workflow.json')
    if (-not (Get-Command psql -ErrorAction SilentlyContinue)) { throw 'psql not on PATH; cannot drop databases.' }
    $prefix = $wf.environment.WSA_TEST_DB_PREFIX
    $names = @($wf.environment.WSA_CATALOG_DB) + @(psql -d postgres -At -c "select datname from pg_database where datname like '${prefix}%'")
    foreach ($n in ($names | Where-Object { $_ })) {
        if ($PSCmdlet.ShouldProcess($n, 'DROP DATABASE')) { psql -d postgres -c "DROP DATABASE IF EXISTS `"$n`" WITH (FORCE)" | Out-Null; $done.databases_dropped += $n }
    }
}
if (-not $KeepFeatureDir -and (Test-Path $fd) -and $PSCmdlet.ShouldProcess($fd, 'archive FEATURE_DIR')) {
    $archive = Join-Path $root (Join-Path $cfg.feature_dir_root '.archive')
    New-Item -ItemType Directory -Force -Path $archive | Out-Null
    Move-Item $fd (Join-Path $archive $Branch) -Force; $done.feature_dir = "archived to $archive"
}
git -C $root worktree prune
$done | Out-WfJson
