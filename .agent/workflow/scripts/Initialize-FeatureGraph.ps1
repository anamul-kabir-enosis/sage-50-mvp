<#
.SYNOPSIS
  intake.prepare_workspace: copy <scope>/graphify-out (config.json graphify.scopes, default src) from the main
  checkout into the feature worktree, and write FEATURE_DIR/graphify-scopes.json. Copy only by default: the copy
  is the incremental baseline. Never blocks intake: a missing graph or graphify install is reported, not thrown.
.EXAMPLE
  ./Initialize-FeatureGraph.ps1 -FeatureDir specs/wsa-09-posting-dll
  ./Initialize-FeatureGraph.ps1 -FeatureDir specs/wsa-09-posting-dll -Force -Update   # resume: copy again, then update
#>
[CmdletBinding(SupportsShouldProcess)]
param(
    [string]$FeatureDir,
    # Run graphify update in the worktree after the copy (needed only when the main graph is older than the worktree).
    [switch]$Update,
    # Replace a graph that already exists in the worktree.
    [switch]$Force
)
#Requires -Version 7.2
Import-Module (Join-Path $PSScriptRoot 'WorkflowLib.psm1') -Force
$ErrorActionPreference = 'Stop'

$fd = Resolve-WfFeatureDir $FeatureDir
$r = Initialize-WfFeatureGraph -FeatureDir $fd -Update:$Update -Force:$Force -WhatIf:$WhatIfPreference
if (-not $WhatIfPreference -and (Test-Path (Join-Path $fd 'workflow-state.json'))) { [void](Update-WfContextPack $fd) }
$r | Out-WfJson
