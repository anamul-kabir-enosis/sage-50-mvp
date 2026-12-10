<# Evaluate-and-refine convergence check. Run after the evaluator writes reviews/er-<stem>-<NN>.md. #>
[CmdletBinding()]
param([string]$FeatureDir, [Parameter(Mandatory)][string]$Artifact, [Parameter(Mandatory)][int]$Iteration)
#Requires -Version 7.2
Import-Module (Join-Path $PSScriptRoot 'WorkflowLib.psm1') -Force
$ErrorActionPreference = 'Stop'

Test-WfErProgress -FeatureDir (Resolve-WfFeatureDir $FeatureDir) -Artifact $Artifact -Iteration $Iteration | Out-WfJson
