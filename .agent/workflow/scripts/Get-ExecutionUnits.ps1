<#
.SYNOPSIS
  Prints the ordered dispatch units (single steps and short circuits) for enabled steps, optionally starting at -From.
  -From may name a disabled step (resume continues at the next enabled step by order) or a step inside a short
  circuit (the circuit is cut so it starts at -From; a cut circuit with one member becomes a single step).
#>
[CmdletBinding()]
param([string]$FeatureDir, [string]$From)
#Requires -Version 7.2
Import-Module (Join-Path $PSScriptRoot 'WorkflowLib.psm1') -Force
$ErrorActionPreference = 'Stop'

$wf = Read-WfJson (Join-Path (Resolve-WfFeatureDir $FeatureDir) 'workflow.json')
$units = @(Get-WfExecutionUnits -Steps $wf.pipeline_steps -Circuits $wf.pipeline_short_circuits)
if ($From) {
    $byId = @{}; foreach ($s in $wf.pipeline_steps) { $byId[$s.id] = $s }
    if (-not $byId.ContainsKey($From)) { throw "Unknown step id: $From" }
    $fromOrder = [int]$byId[$From].order
    $out = @()
    foreach ($u in $units) {
        if ($u.type -eq 'single') {
            if ([int]$byId[$u.step_id].order -ge $fromOrder) { $out += $u }
            continue
        }
        $keep = @($u.step_ids | Where-Object { [int]$byId[$_].order -ge $fromOrder })
        if ($keep.Count -eq $u.step_ids.Count) { $out += $u }
        elseif ($keep.Count -ge 2) { $out += [ordered]@{ type = 'short_circuit'; id = $u.id; step_ids = $keep } }
        elseif ($keep.Count -eq 1) { $s = $byId[$keep[0]]; $out += [ordered]@{ type = 'single'; step_id = $s.id; kind = $s.kind; skill = $s.skill } }
    }
    $units = $out
}
ConvertTo-Json -InputObject @($units) -Depth 32
