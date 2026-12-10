<#
.SYNOPSIS
  Resolves the stack profile, layers and risk tier for a ticket from its owned paths. Writes nothing.
.EXAMPLE
  ./Resolve-Profile.ps1 -Issue 10
  ./Resolve-Profile.ps1 -OwnedPaths 'src/native/Workshop.Shell/Dialogs/ItemDlg.*','src/managed/Workshop.Data/Items/**' -RiskTier high
#>
[CmdletBinding(DefaultParameterSetName = 'Paths')]
param(
    [Parameter(ParameterSetName = 'Paths', Mandatory)][string[]]$OwnedPaths,
    [Parameter(ParameterSetName = 'Issue', Mandatory)][string]$Issue,
    [ValidateSet('', 'low', 'medium', 'high')][string]$RiskTier = ''
)
#Requires -Version 7.2
Import-Module (Join-Path $PSScriptRoot 'WorkflowLib.psm1') -Force
$ErrorActionPreference = 'Stop'

if ($PSCmdlet.ParameterSetName -eq 'Issue') {
    $info = Get-WfIssueInfo -Issue $Issue -Repo (Get-WfConfig).github_repo
    $OwnedPaths = $info.owned_paths
    if (-not $OwnedPaths) { throw "Issue #$($info.number) has no '**Owns:**' paths in its body." }
}
$OwnedPaths = @($OwnedPaths | ForEach-Object { $_ -split ',' } | ForEach-Object { $_.Trim() } | Where-Object { $_ })
$r = Resolve-WfProfile -OwnedPaths $OwnedPaths -RiskTier $RiskTier
[ordered]@{
    profile_id           = $r.profile_id
    layers               = $r.layers
    risk_tier            = $r.risk_tier
    ui_surface           = [bool]$r.profile.ui_surface
    primary_verification = @($r.profile.primary_verification)
    rules                = @($r.profile.rules)
    test_projects        = @($r.profile.test_projects)
    human_gates          = $r.human_gates
    owned_paths          = @($OwnedPaths)
} | Out-WfJson
