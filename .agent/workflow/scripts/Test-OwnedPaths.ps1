<# Exit 1 when the feature branch or working tree touches a file outside workflow.json -> owned_paths
   (plus docs/evidence/<key>/**, docs/traceability/<key>.md, and the .h paired with an owned .cpp). #>
[CmdletBinding()]
param([string]$FeatureDir)
#Requires -Version 7.2
Import-Module (Join-Path $PSScriptRoot 'WorkflowLib.psm1') -Force
$ErrorActionPreference = 'Stop'

$r = Test-WfOwnedPaths -FeatureDir (Resolve-WfFeatureDir $FeatureDir)
$r | Out-WfJson
if (-not $r.ok) { exit 1 }
