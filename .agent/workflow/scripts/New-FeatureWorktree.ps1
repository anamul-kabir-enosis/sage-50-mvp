<#
.SYNOPSIS
  Creates (or reuses) the git worktree for a feature branch at <repo>/.worktrees/<branch> and links .claude to .agent.
  Progress goes to stderr; the last stdout line is JSON {branch, worktree, action}.
#>
[CmdletBinding(SupportsShouldProcess)]
param(
    [Parameter(Mandatory)][ValidatePattern('^wsa-\d{2}-[a-z0-9-]+$')][string]$Branch,
    [string]$BaseBranch,
    [string]$RepoRoot
)
#Requires -Version 7.2
Import-Module (Join-Path $PSScriptRoot 'WorkflowLib.psm1') -Force
$ErrorActionPreference = 'Stop'

$cfg = Get-WfConfig
if (-not $RepoRoot) { $RepoRoot = Get-MainRepoRoot -From $PSScriptRoot }
if (-not $BaseBranch) { $BaseBranch = $cfg.base_branch }
$wt = (Join-Path $RepoRoot (Join-Path $cfg.worktree_root $Branch)) -replace '\\', '/'
$action = 'reused'

if (-not (Test-Path $wt)) {
    git -C $RepoRoot show-ref --verify --quiet "refs/heads/$Branch"
    $hasLocal = ($LASTEXITCODE -eq 0)
    git -C $RepoRoot show-ref --verify --quiet "refs/remotes/origin/$Branch"
    $hasRemote = ($LASTEXITCODE -eq 0)
    if ($PSCmdlet.ShouldProcess($wt, "git worktree add ($Branch)")) {
        if ($hasLocal) { git -C $RepoRoot worktree add $wt $Branch 2>&1 | Write-Host; $action = 'attached-local' }
        elseif ($hasRemote) { git -C $RepoRoot worktree add -b $Branch $wt "origin/$Branch" 2>&1 | Write-Host; $action = 'attached-remote' }
        else {
            git -C $RepoRoot fetch origin $BaseBranch 2>&1 | Write-Host
            $base = "origin/$BaseBranch"
            git -C $RepoRoot rev-parse --verify --quiet $base | Out-Null
            if ($LASTEXITCODE -ne 0) { $base = $BaseBranch }
            git -C $RepoRoot worktree add -b $Branch $wt $base 2>&1 | Write-Host
            $action = 'created'
        }
        if ($LASTEXITCODE -ne 0) { throw "git worktree add failed for $Branch" }
    } else { $action = 'what-if' }
}

$links = Join-Path $wt '.agent/setup-links.ps1'
if ($action -ne 'what-if') {
    if (-not (Test-Path $links)) { throw "Worktree $wt has no .agent/ folder: commit .agent/ to the base branch before intake." }
    & $links -Root $wt 2>&1 | Write-Host
}

[ordered]@{ branch = $Branch; base_branch = $BaseBranch; worktree = $wt; action = $action } | ConvertTo-Json -Compress
