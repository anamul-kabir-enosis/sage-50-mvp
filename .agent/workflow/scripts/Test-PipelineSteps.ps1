<# Validates workflow.json pipeline_steps against phases.json and validates pipeline_short_circuits and gate_batches. Exit 1 on errors. #>
[CmdletBinding()]
param([string]$FeatureDir)
#Requires -Version 7.2
Import-Module (Join-Path $PSScriptRoot 'WorkflowLib.psm1') -Force
$ErrorActionPreference = 'Stop'

$fd = Resolve-WfFeatureDir $FeatureDir
$wf = Read-WfJson (Join-Path $fd 'workflow.json')
$phases = (Read-WfJson (Join-Path (Get-WfRoot) 'phases.json')).phases
$errors = @()
foreach ($s in $wf.pipeline_steps) {
    if (-not $phases.Contains($s.id)) { $errors += "step $($s.id) missing from phases.json" }
}
if ($wf.Contains('gate_batches')) { $errors += @(Test-WfGateBatches -Steps $wf.pipeline_steps -GateBatches $wf.gate_batches) }
$errors += @(Test-WfShortCircuits -Steps $wf.pipeline_steps -Circuits $wf.pipeline_short_circuits)
[ordered]@{ ok = ($errors.Count -eq 0); errors = @($errors) } | Out-WfJson
if ($errors.Count) { exit 1 }
