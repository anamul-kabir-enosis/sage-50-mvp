<#
.SYNOPSIS
  Intake for one GitHub issue: resolve ticket + owned paths -> profile -> worktree -> FEATURE_DIR.
  Run from the main checkout. Prints one JSON object (the intake summary) on stdout.
.EXAMPLE
  ./Invoke-Intake.ps1 -Issue 10 -TddMode wave
  ./Invoke-Intake.ps1 -Issue WSA-09 -TddMode canonical -RiskTier high -WhatIf   # the approval screen; creates nothing
#>
[CmdletBinding(SupportsShouldProcess)]
param(
    [Parameter(Mandatory)][string]$Issue,
    [Parameter(Mandatory)][ValidateSet('wave', 'canonical')][string]$TddMode,
    [ValidateSet('', 'low', 'medium', 'high')][string]$RiskTier = '',
    [string]$ShortName,
    [string]$BaseBranch,
    # Run the grilling round before specify, in place of clarify (trial; off by default).
    [switch]$Grill,
    # Accept owned paths that match no profile (they then add no layer). Use only after checking the ticket.
    [switch]$AllowUnmatched
)
#Requires -Version 7.2
Import-Module (Join-Path $PSScriptRoot 'WorkflowLib.psm1') -Force
$ErrorActionPreference = 'Stop'

$cfg = Get-WfConfig
if (-not (Get-Command gh -ErrorAction SilentlyContinue)) { throw 'GitHub CLI (gh) is required.' }
$info = Get-WfIssueInfo -Issue $Issue -Repo $cfg.github_repo
if ($info.state -ne 'OPEN') { throw "Issue #$($info.number) is $($info.state)." }
if (-not $info.owned_paths) { throw "Issue #$($info.number) lists no owned paths ('- **Owns ...:** `path`'). Fix the ticket before intake." }

$nn = $info.ticket_key.Substring(4)
$slug = if ($ShortName) { ConvertTo-WfSlug $ShortName 6 } else { ConvertTo-WfSlug $info.ticket_title 4 }
$branch = "wsa-$nn-$slug"

$openDeps = @()
foreach ($d in $info.depends_on) {
    $st = gh issue view $d --repo $cfg.github_repo --json number,state,title | ConvertFrom-Json
    if ($st.state -ne 'CLOSED') { $openDeps += "#$($st.number) $($st.title)" }
}

$scope = Resolve-WfProfile -OwnedPaths $info.owned_paths -RiskTier $RiskTier
if ($scope.unmatched.Count -and -not $AllowUnmatched) {
    throw ("Owned paths match no profile: $($scope.unmatched -join ', '). Add the prefix to a profile in " +
        '.agent/workflow/profiles/, or re-run with -AllowUnmatched after checking the ticket.')
}
$cfgBase = if ($BaseBranch) { $BaseBranch } else { $cfg.base_branch }
$repoRoot = Get-MainRepoRoot -From $PSScriptRoot
git -C $repoRoot fetch origin $cfgBase --quiet 2>$null
$baseRef = "origin/$cfgBase"
git -C $repoRoot rev-parse --verify --quiet "$baseRef^{commit}" 2>$null | Out-Null
if ($LASTEXITCODE -ne 0) { $baseRef = $cfgBase }
git -C $repoRoot cat-file -e "$($baseRef):.agent/workflow/config.json" 2>$null
if ($LASTEXITCODE -ne 0) {
    throw "$baseRef has no committed .agent/ folder. Commit and push .agent/, CLAUDE.md and .gitignore to $cfgBase first: worktrees are cut from it and workers run .agent scripts from the worktree."
}
$summary = [ordered]@{
    ticket_key = $info.ticket_key; issue = $info.number; title = $info.ticket_title; branch = $branch
    profile_id = $scope.profile_id; layers = $scope.layers; risk_tier = $scope.risk_tier; tdd_mode = $TddMode
    owned_paths = $info.owned_paths; unmatched_paths = $scope.unmatched; open_dependencies = $openDeps
}
if ($WhatIfPreference) {
    # Everything the operator needs to approve the run before it is created (pre-intake.md).
    $tier = $scope.risk_tiers.risk_tiers[$scope.risk_tier]
    $steps = New-WfPipelineSteps -Profile $scope.profile -RiskTier $scope.risk_tier -RiskTiers $scope.risk_tiers -Grill:$Grill
    $summary.ui_surface = [bool]$scope.profile.ui_surface
    $summary.enabled_steps = @($steps | Where-Object { $_.enabled } | ForEach-Object { $_.id })
    $summary.disabled_steps = @($steps | Where-Object { -not $_.enabled } | ForEach-Object { $_.id })
    $summary.human_stops = @(Get-WfExecutionUnits -Steps $steps -Circuits @() -GateBatches $tier.gate_batches |
            Where-Object { $_.type -eq 'gate_batch' -or $_.kind -eq 'human_gate' } |
            ForEach-Object { if ($_.type -eq 'gate_batch') { $_.step_ids -join ' + ' } else { $_.step_id } })
    $summary.er_max_iterations = $tier.er_max_iterations
    $summary.review_passes = $tier.review_passes
    $summary.code_graph = @(Get-WfGraphState -RepoRoot $repoRoot -BaseRef $baseRef)
    $summary.what_if = $true; $summary | Out-WfJson; return
}

$wtJson = & (Join-Path $PSScriptRoot 'New-FeatureWorktree.ps1') -Branch $branch -BaseBranch $BaseBranch | Select-Object -Last 1
$wt = $wtJson | ConvertFrom-Json

$init = & (Join-Path $PSScriptRoot 'Initialize-FeatureArtifacts.ps1') -TicketKey $info.ticket_key -IssueNumber $info.number `
    -Title $info.ticket_title -Branch $branch -Worktree $wt.worktree -OwnedPaths $info.owned_paths -TddMode $TddMode `
    -RiskTier $scope.risk_tier -DependsOn $info.depends_on -IssueUrl $info.url -BaseBranch $wt.base_branch -Grill:$Grill | ConvertFrom-Json

$summary.worktree = $wt.worktree
$summary.worktree_action = $wt.action
$summary.feature_dir = $init.feature_dir
$summary.ui_surface = $init.ui_surface
$summary.enabled_steps = $init.enabled_steps
$summary | Out-WfJson
