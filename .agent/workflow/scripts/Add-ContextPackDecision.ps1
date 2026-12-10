<# Records one human decision line "[gate] text" and regenerates context-pack.md. Call at every sign-off gate. #>
[CmdletBinding()]
param([string]$FeatureDir, [Parameter(Mandatory)][string]$Gate, [Parameter(Mandatory)][string]$Text)
#Requires -Version 7.2
Import-Module (Join-Path $PSScriptRoot 'WorkflowLib.psm1') -Force
$ErrorActionPreference = 'Stop'

Add-WfContextPackDecision -FeatureDir (Resolve-WfFeatureDir $FeatureDir) -Gate $Gate -Text $Text
