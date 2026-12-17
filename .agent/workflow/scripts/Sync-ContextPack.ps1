<# Regenerates FEATURE_DIR/context-pack.md (every worker dispatch names its path). #>
[CmdletBinding()]
param([string]$FeatureDir)
#Requires -Version 7.2
Import-Module (Join-Path $PSScriptRoot 'WorkflowLib.psm1') -Force
$ErrorActionPreference = 'Stop'

$fd = Resolve-WfFeatureDir $FeatureDir
[void](Sync-WfRevisions -FeatureDir $fd)
Update-WfContextPack -FeatureDir $fd
