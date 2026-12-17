<#
.SYNOPSIS
  Prints the ordered dispatch units for enabled steps, optionally starting at -From. Unit types:
    single        {step_id, kind, skill, agent, docs, evaluate_target}
    short_circuit {id, step_ids, agent, docs}: one worker runs the steps in order
    gate_batch    {id, step_ids, gates}: human gates the parent asks in one message
  agent is the subagent_type to dispatch and docs the phase docs (absolute paths on the main checkout), both from phases.json.
  -From may name a disabled step (resume continues at the next enabled step by order) or a step inside a short
  circuit (the circuit is cut so it starts at -From; a cut circuit with one member becomes a single step).
  A gate batch keeps every gate that has no decision yet, also the ones ordered before -From.
#>
[CmdletBinding()]
param([string]$FeatureDir, [string]$From, [switch]$NextOnly)
#Requires -Version 7.2
Import-Module (Join-Path $PSScriptRoot 'WorkflowLib.psm1') -Force
$ErrorActionPreference = 'Stop'

$fd = Resolve-WfFeatureDir $FeatureDir
$wf = Read-WfJson (Join-Path $fd 'workflow.json')
$batches = if ($wf.Contains('gate_batches')) { $wf.gate_batches } else { @() }
$units = @(Get-WfExecutionUnits -Steps $wf.pipeline_steps -Circuits $wf.pipeline_short_circuits -GateBatches $batches)
$byId = @{}; foreach ($s in $wf.pipeline_steps) { $byId[$s.id] = $s }
if ($From) {
    if (-not $byId.ContainsKey($From)) { throw "Unknown step id: $From" }
    $fromOrder = [int]$byId[$From].order
    $state = Read-WfJson (Get-StatePath $fd)
    $out = @()
    foreach ($u in $units) {
        if ($u.type -eq 'single') {
            if ([int]$byId[$u.step_id].order -ge $fromOrder) { $out += $u }
            continue
        }
        if ($u.type -eq 'gate_batch') {
            if ([int]$byId[$u.step_ids[-1]].order -lt $fromOrder) { continue }
            $open = @($u.step_ids | Where-Object { $k = $byId[$_].gate; -not ($state.gates.Contains($k) -and $state.gates[$k].status -in 'approve', 'skip', 'skipped') })
            if ($open.Count -ge 2) { $out += [ordered]@{ type = 'gate_batch'; id = $u.id; step_ids = $open } }
            elseif ($open.Count -eq 1) { $s = $byId[$open[0]]; $out += [ordered]@{ type = 'single'; step_id = $s.id; kind = $s.kind; skill = $s.skill } }
            continue
        }
        $keep = @($u.step_ids | Where-Object { [int]$byId[$_].order -ge $fromOrder })
        if ($keep.Count -eq $u.step_ids.Count) { $out += $u }
        elseif ($keep.Count -ge 2) { $out += [ordered]@{ type = 'short_circuit'; id = $u.id; step_ids = $keep } }
        elseif ($keep.Count -eq 1) { $s = $byId[$keep[0]]; $out += [ordered]@{ type = 'single'; step_id = $s.id; kind = $s.kind; skill = $s.skill } }
    }
    $units = $out
}
if ($NextOnly) { $units = @($units | Select-Object -First 1) }

# How to dispatch each unit, so that the parent never opens phases.json.
$catalog = Read-WfJson (Join-Path (Get-WfRoot) 'phases.json')
$root = (Get-WfRoot) -replace '\\', '/'
foreach ($u in $units) {
    $ids = @(if ($u.type -eq 'single') { $u.step_id } else { $u.step_ids })
    if ($u.type -eq 'gate_batch') { $u.gates = @($ids | ForEach-Object { $byId[$_].gate }); continue }
    if ($byId[$ids[0]].kind -ne 'agent') { if ($byId[$ids[0]].Contains('gate')) { $u.gate = $byId[$ids[0]].gate }; continue }
    $p = $catalog.phases[$ids[0]]
    if (-not $p) { continue }
    $u.agent = if ($p.Contains('agent')) { $p.agent } else { $catalog.default_agent }
    $u.docs = @($ids | ForEach-Object { [System.IO.Path]::GetFullPath((Join-Path $root $catalog.phases[$_].doc)) -replace '\\', '/' })
    if ($p.Contains('evaluate_target')) { $u.evaluate_target = $p.evaluate_target }
    if ($byId[$ids[0]].Contains('gate')) { $u.gate = $byId[$ids[0]].gate }
}
ConvertTo-Json -InputObject @($units) -Depth 32
