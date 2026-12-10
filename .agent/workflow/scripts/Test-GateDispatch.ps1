<# Prints {"action":"skip"|"dispatch","reason":...}. Skip only when the gate passed and its bound revision still matches. #>
[CmdletBinding()]
param([string]$FeatureDir, [Parameter(Mandatory)][string]$Gate)
#Requires -Version 7.2
Import-Module (Join-Path $PSScriptRoot 'WorkflowLib.psm1') -Force
$ErrorActionPreference = 'Stop'

Get-WfGateDispatchDecision -FeatureDir (Resolve-WfFeatureDir $FeatureDir) -Gate $Gate | Out-WfJson
