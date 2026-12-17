<#
.SYNOPSIS
  intake.prepare_workspace: copy <scope>/graphify-out (config.json graphify.scopes, default src) from the main
  checkout into the feature worktree, update the copy to the worktree's code (offline, no LLM, a few seconds), and
  write FEATURE_DIR/graphify-scopes.json. Never blocks intake: a missing graph, a missing graphify or a failed
  update is reported, not thrown.
.EXAMPLE
  ./Initialize-FeatureGraph.ps1 -FeatureDir specs/wsa-09-posting-dll
  ./Initialize-FeatureGraph.ps1 -FeatureDir specs/wsa-09-posting-dll -Force   # copy again, then update
#>
[CmdletBinding(SupportsShouldProcess)]
param(
    [string]$FeatureDir,
    # Copy only.
    [switch]$NoUpdate,
    # Replace a graph that already exists in the worktree.
    [switch]$Force
)
#Requires -Version 7.2
Import-Module (Join-Path $PSScriptRoot 'WorkflowLib.psm1') -Force
$ErrorActionPreference = 'Stop'

$fd = Resolve-WfFeatureDir $FeatureDir
$r = Initialize-WfFeatureGraph -FeatureDir $fd -NoUpdate:$NoUpdate -Force:$Force -WhatIf:$WhatIfPreference
if (-not $WhatIfPreference -and (Test-Path (Join-Path $fd 'workflow-state.json'))) { [void](Update-WfContextPack $fd) }
$r | Out-WfJson
