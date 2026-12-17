<#
.SYNOPSIS
  Reports the feature worktrees under .worktrees/ whose work is merged, with their size. Changes nothing without -Remove.
  A worktree is removable when all of these hold: its branch has a merged PR and no open one, its tree is clean
  (tracked and untracked), and its HEAD is contained in origin/<base> or is the head commit of a merged PR.
  -Remove removes the removable ones through Remove-FeatureWorktree.ps1 (the caller asks the operator first).
  Branches are kept unless -DeleteBranch; FEATURE_DIR is archived to specs/.archive unless -KeepFeatureDir.
#>
[CmdletBinding()]
param([switch]$Remove, [switch]$DeleteBranch, [switch]$KeepFeatureDir, [switch]$NoSize)
#Requires -Version 7.2
Import-Module (Join-Path $PSScriptRoot 'WorkflowLib.psm1') -Force
$ErrorActionPreference = 'Stop'

$cfg = Get-WfConfig
$root = Get-MainRepoRoot -From $PSScriptRoot
git -C $root fetch origin $cfg.base_branch --quiet 2>$null
$wtRoot = ((Join-Path $root $cfg.worktree_root) -replace '\\', '/').TrimEnd('/') + '/'
$prJson = gh pr list --repo $cfg.github_repo --state all --limit 500 --json number,state,headRefName,headRefOid
if ($LASTEXITCODE -ne 0) { throw 'gh pr list failed: cannot tell which branches are merged.' }
$prs = @($prJson | ConvertFrom-Json)

$items = @(); $cur = $null
foreach ($l in @(git -C $root worktree list --porcelain) + '') {
    if ($l -match '^worktree (.+)$') { $cur = @{ path = $Matches[1] -replace '\\', '/'; branch = $null } }
    elseif ($l -match '^branch refs/heads/(.+)$') { $cur.branch = $Matches[1] }
    elseif (-not $l -and $cur) { if ($cur.path.StartsWith($wtRoot, [StringComparison]::OrdinalIgnoreCase)) { $items += $cur }; $cur = $null }
}

$report = foreach ($w in $items) {
    $folder = $w.path.Substring($wtRoot.Length)
    $head = (git -C $w.path rev-parse HEAD).Trim()
    $mine = @($prs | Where-Object { $_.headRefName -eq $w.branch })
    $merged = @($mine | Where-Object state -eq 'MERGED')
    $dirty = @(git -C $w.path status --porcelain)
    git -C $root merge-base --is-ancestor $head "origin/$($cfg.base_branch)" 2>$null
    $contained = $LASTEXITCODE -eq 0
    $why = if (-not $w.branch) { 'detached HEAD' }
    elseif ($folder -ne $w.branch) { "folder name differs from branch $($w.branch): remove it by hand" }
    elseif (@($mine | Where-Object state -eq 'OPEN').Count) { 'open PR' }
    elseif (-not $merged.Count) { 'no merged PR' }
    elseif ($dirty.Count) { "$($dirty.Count) uncommitted or untracked file(s)" }
    elseif (-not $contained -and $merged.headRefOid -notcontains $head) { 'commits that are not merged' }
    else { '' }
    $mb = if ($NoSize) { $null } else { [Math]::Round(((Get-ChildItem -LiteralPath $w.path -Recurse -File -Force -ErrorAction SilentlyContinue | Measure-Object Length -Sum).Sum ?? 0) / 1MB) }
    [ordered]@{ folder = $folder; branch = $w.branch; pr = @($merged.number); removable = ($why -eq ''); reason = $why; size_mb = $mb; removed = $false }
}
$report = @($report)
if ($Remove) {
    foreach ($r in @($report | Where-Object { $_.removable })) {
        $res = & (Join-Path $PSScriptRoot 'Remove-FeatureWorktree.ps1') -Branch $r.branch -DeleteBranch:$DeleteBranch -KeepFeatureDir:$KeepFeatureDir -Confirm:$false | ConvertFrom-Json
        $r.removed = -not (Test-Path -LiteralPath (Join-Path $wtRoot $r.folder))
        $r.feature_dir = $res.feature_dir
    }
}
$can = @($report | Where-Object { $_.removable })
[ordered]@{
    removable = $can.Count
    removable_mb = $(if ($NoSize) { $null } else { [int](($can | ForEach-Object { $_.size_mb } | Measure-Object -Sum).Sum ?? 0) })
    worktrees = $report
} | Out-WfJson
