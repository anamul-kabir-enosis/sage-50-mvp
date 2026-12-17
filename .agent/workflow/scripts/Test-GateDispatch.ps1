<# Prints {"action":"skip"|"dispatch"|"carry"|"ask","reason":...}.
   skip: passed and its bound revision still matches. dispatch: run the review.
   carry: it passed earlier, the artifact changed and the pass cap is used up: no re-review, list it in the next gate brief.
   ask: it failed (or HEAD moved) and the pass cap is used up: the operator decides. Caps: workflow.json -> review_passes. #>
[CmdletBinding()]
param([string]$FeatureDir, [Parameter(Mandatory)][string]$Gate)
#Requires -Version 7.2
Import-Module (Join-Path $PSScriptRoot 'WorkflowLib.psm1') -Force
$ErrorActionPreference = 'Stop'

Get-WfGateDispatchDecision -FeatureDir (Resolve-WfFeatureDir $FeatureDir) -Gate $Gate | Out-WfJson
