<# Single writer of workflow-state.json -> gates.<key>. Derives bound_revision unless -BoundRevision is given.
   Agent gates count one review pass per verdict; -Override (the operator accepts a failed review) counts none. #>
[CmdletBinding()]
param(
    [string]$FeatureDir,
    [Parameter(Mandatory)][string]$Gate,
    [Parameter(Mandatory)][string]$Status,
    [string]$BoundRevision,
    [string]$AgentsJson,
    [string[]]$HumanOwner,
    [string]$UxRunId,
    [switch]$Override
)
#Requires -Version 7.2
Import-Module (Join-Path $PSScriptRoot 'WorkflowLib.psm1') -Force
$ErrorActionPreference = 'Stop'

Set-WfGateStatus -FeatureDir (Resolve-WfFeatureDir $FeatureDir) -Gate $Gate -Status $Status -BoundRevision $BoundRevision `
    -AgentsJson $AgentsJson -HumanOwner $HumanOwner -UxRunId $UxRunId -Override:$Override | Out-WfJson
