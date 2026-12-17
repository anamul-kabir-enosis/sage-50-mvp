<#
.SYNOPSIS
  Materializes FEATURE_DIR (<repo>/specs/<branch>/): workflow.json, workflow-state.json, feature-env.ps1,
  context-pack.md and the empty reviews/, checklists/, .scratchpad/ folders. Idempotent for workflow-state.json
  (an existing state file is never overwritten; pass -Force to reset it).
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory)][ValidatePattern('^WSA-\d{2}$')][string]$TicketKey,
    [Parameter(Mandatory)][int]$IssueNumber,
    [Parameter(Mandatory)][string]$Title,
    [Parameter(Mandatory)][string]$Branch,
    [Parameter(Mandatory)][string]$Worktree,
    [Parameter(Mandatory)][string[]]$OwnedPaths,
    [Parameter(Mandatory)][ValidateSet('wave', 'canonical')][string]$TddMode,
    [ValidateSet('', 'low', 'medium', 'high')][string]$RiskTier = '',
    [int[]]$DependsOn = @(),
    [string]$IssueUrl = '',
    [string]$BaseBranch,
    [string]$RepoRoot,
    # Run the grilling round before specify, in place of clarify (trial; off by default).
    [switch]$Grill,
    [switch]$Force
)
#Requires -Version 7.2
Import-Module (Join-Path $PSScriptRoot 'WorkflowLib.psm1') -Force
$ErrorActionPreference = 'Stop'

$cfg = Get-WfConfig
if (-not $RepoRoot) { $RepoRoot = Get-MainRepoRoot -From $PSScriptRoot }
if (-not $BaseBranch) { $BaseBranch = $cfg.base_branch }
$featureDir = (Join-Path $RepoRoot (Join-Path $cfg.feature_dir_root $Branch)) -replace '\\', '/'
foreach ($d in '', 'reviews', 'checklists', 'contracts', '.scratchpad') { New-Item -ItemType Directory -Force -Path (Join-Path $featureDir $d) | Out-Null }

$scope = Resolve-WfProfile -OwnedPaths $OwnedPaths -RiskTier $RiskTier
$prof = $scope.profile
$steps = New-WfPipelineSteps -Profile $prof -RiskTier $scope.risk_tier -RiskTiers $scope.risk_tiers -Grill:$Grill
$tier = $scope.risk_tiers.risk_tiers[$scope.risk_tier]
$sharedCircuits = (Read-WfJson (Join-Path (Get-WfRoot) 'profiles/_shared/default-short-circuits.json')).pipeline_short_circuits
$circuits = if ($prof.Contains('pipeline_short_circuits')) { $prof.pipeline_short_circuits } else { $sharedCircuits }
$circuits = @(Remove-WfDisabledFromCircuits -Steps $steps -Circuits $circuits)
$errors = @(Test-WfShortCircuits -Steps $steps -Circuits $circuits) + @(Test-WfGateBatches -Steps $steps -GateBatches $tier.gate_batches)
if ($errors) { throw "Short-circuit or gate-batch validation failed: $($errors -join '; ')" }

$keyLower = $TicketKey.ToLowerInvariant() -replace '-', ''
$envBlock = [ordered]@{
    WSA_FEATURE_DIR    = $featureDir
    WSA_CATALOG_DB     = $cfg.postgres.catalog_db_format.Replace('{key}', $keyLower)
    WSA_TEST_DB_PREFIX = $cfg.postgres.test_db_prefix_format.Replace('{key}', $keyLower)
}

$wf = [ordered]@{
    pipeline                = $cfg.pipeline
    ticket_key              = $TicketKey
    issue_number            = $IssueNumber
    issue_url               = $IssueUrl
    title                   = $Title
    short_name              = ($Branch -replace '^wsa-\d{2}-', '')
    branch                  = $Branch
    base_branch             = $BaseBranch
    repo_root               = $RepoRoot -replace '\\', '/'
    worktree                = $Worktree -replace '\\', '/'
    feature_dir             = $featureDir
    depends_on              = @($DependsOn)
    owned_paths             = @($OwnedPaths)
    profile                 = $scope.profile_id
    layers                  = @($scope.layers)
    risk_tier               = $scope.risk_tier
    tdd                     = $true
    tdd_mode                = $TddMode
    ui_surface              = [bool]$prof.ui_surface
    primary_verification    = @($prof.primary_verification)
    rules                   = @($prof.rules)
    test_projects           = @($prof.test_projects)
    foundational_test_infra = [bool]$prof.foundational_test_infra
    customer_review_policy  = [ordered]@{
        discovery = Resolve-WfReviewPolicy $prof $scope.risk_tier 'discovery'
        release   = $(if ($prof.ui_surface) { Resolve-WfReviewPolicy $prof $scope.risk_tier 'release' } else { 'none' })
    }
    human_gates             = $scope.human_gates
    gate_batches            = @($tier.gate_batches)
    review_passes           = $tier.review_passes
    grill                   = [bool]$Grill
    evaluate_and_refine     = [ordered]@{ max_iterations = $tier.er_max_iterations; rubric = '.agent/workflow/rubrics.md' }
    environment             = $envBlock
    pipeline_steps          = @($steps)
    pipeline_short_circuits = @($circuits)
}
Write-WfJson $wf (Join-Path $featureDir 'workflow.json')

$statePath = Join-Path $featureDir 'workflow-state.json'
if ($Force -or -not (Test-Path $statePath)) {
    $state = Read-WfJson (Join-Path (Get-WfRoot) 'templates/workflow-state.initial.json')
    $state.ticket_key = $TicketKey; $state.issue_number = $IssueNumber; $state.branch = $Branch
    $state.profile = $scope.profile_id; $state.risk_tier = $scope.risk_tier; $state.test_session.profile = $scope.profile_id
    Write-WfJson $state $statePath
}

$envLines = @('# Generated by Initialize-FeatureArtifacts.ps1. Dot-source before build/test commands for this feature.')
foreach ($k in $envBlock.Keys) { $envLines += "`$env:$k = '$($envBlock[$k])'" }
[System.IO.File]::WriteAllText((Join-Path $featureDir 'feature-env.ps1'), ($envLines -join "`n") + "`n", [System.Text.UTF8Encoding]::new($false))

[void](Sync-WfRevisions -FeatureDir $featureDir)
[void](Update-WfContextPack -FeatureDir $featureDir)

[ordered]@{
    feature_dir   = $featureDir
    workflow_json = "$featureDir/workflow.json"
    branch        = $Branch
    profile_id    = $scope.profile_id
    layers        = @($scope.layers)
    risk_tier     = $scope.risk_tier
    ui_surface    = [bool]$prof.ui_surface
    enabled_steps = @($steps | Where-Object { $_.enabled } | ForEach-Object { $_.id })
} | Out-WfJson
