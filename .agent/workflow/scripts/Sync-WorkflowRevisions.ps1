<# Recomputes revisions.* and marks dependent gates stale when a tracked artifact changed. Also regenerates context-pack.md. #>
[CmdletBinding()]
param([string]$FeatureDir)
#Requires -Version 7.2
Import-Module (Join-Path $PSScriptRoot 'WorkflowLib.psm1') -Force
$ErrorActionPreference = 'Stop'

$fd = Resolve-WfFeatureDir $FeatureDir
$r = Sync-WfRevisions -FeatureDir $fd
if (Test-Path (Join-Path $fd 'workflow.json')) { [void](Update-WfContextPack -FeatureDir $fd) }
$r | Out-WfJson
