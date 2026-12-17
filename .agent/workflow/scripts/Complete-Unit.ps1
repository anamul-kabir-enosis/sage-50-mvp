<#
.SYNOPSIS
  The parent's one call after every unit: gate(s) -> decision(s) -> revision sync + context pack -> history -> next phase.
  -Phase accepts several ids (a short circuit or a gate batch); each gets one history row.
  -Gate accepts several gates that got the same -GateStatus (a gate batch approved as a whole).
  -Decision adds one context-pack line per gate (or for the phase when there is no gate).
  -Override records an operator's acceptance of a failed review; it does not count as a review pass.
  Without -SetCurrentPhase the next phase is derived: implement.phase repeats while tasks.md has open tasks, gates that a
  later batch asks are passed over, and 'done' means nothing is left.
  Prints one compact JSON line: {phase, next, gate, stale_gates, over_limit, wave, brief, fresh_session}.
    wave / brief   : when next is implement.phase, the first phase of tasks.md with open tasks and its wave brief
    fresh_session  : true when the operator just answered a gate and next is a session boundary (config.json)
#>
[CmdletBinding()]
param(
    [string]$FeatureDir,
    [Parameter(Mandatory)][string[]]$Phase,
    [string]$Skill = 'parent',
    [string[]]$Gate,
    [string]$GateStatus,
    [string]$BoundRevision,
    [string]$AgentsJson,
    [string[]]$HumanOwner,
    [string]$UxRunId,
    [switch]$Override,
    [string]$Decision,
    [string]$SetCurrentPhase,
    [ValidateSet('', 'pending', 'in_progress', 'blocked', 'completed', 'stopped')][string]$Status = '',
    [string]$Wave,
    [string]$Commit
)
#Requires -Version 7.2
Import-Module (Join-Path $PSScriptRoot 'WorkflowLib.psm1') -Force
$ErrorActionPreference = 'Stop'

$fd = Resolve-WfFeatureDir $FeatureDir
$split = { param($v) @($v | Where-Object { $_ } | ForEach-Object { $_ -split ',' } | ForEach-Object { $_.Trim() } | Where-Object { $_ }) }
$phases = @(& $split $Phase)
$gates = @(& $split $Gate)
if ([bool]$gates.Count -xor [bool]$GateStatus) { throw '-Gate and -GateStatus go together.' }
$wf = Read-WfJson (Get-WorkflowPath $fd)

foreach ($g in $gates) {
    [void](Set-WfGateStatus -FeatureDir $fd -Gate $g -Status $GateStatus -BoundRevision $BoundRevision `
            -AgentsJson $AgentsJson -HumanOwner $HumanOwner -UxRunId $UxRunId -Override:$Override)
}
if ($Decision) { [void](Add-WfContextPackDecision -FeatureDir $fd -Gate $(if ($gates.Count) { $gates -join '+' } else { $phases[-1] }) -Text $Decision) }

$rev = Sync-WfRevisions -FeatureDir $fd
[void](Update-WfContextPack -FeatureDir $fd)

$waves = @(Get-WfWaves $fd)
$openWave = $waves | Where-Object { $_.open -gt 0 } | Select-Object -First 1
$last = $phases[-1]
$halted = $Status -in 'blocked', 'stopped'
$next = $SetCurrentPhase
if (-not $next -and $halted) { $next = $last }
if (-not $next) {
    # A wave or a converge round that leaves open tasks goes back to implement.phase.
    $next = if ($last -in 'implement.phase', 'implement.converge' -and $openWave) { 'implement.phase' } else { Get-WfNextStep -Workflow $wf -After $last }
}

for ($i = 0; $i -lt $phases.Count; $i++) {
    $row = @{ FeatureDir = $fd; Phase = $phases[$i]; Skill = $Skill }
    $isLast = $i -eq $phases.Count - 1
    if ($GateStatus -and ($isLast -or $gates.Count -gt 1)) { $row.GateStatus = $GateStatus }
    if ($isLast) {
        if ($next -and $next -ne 'done') { $row.SetCurrentPhase = $next }
        if ($Status) { $row.Status = $Status }
        if ($Wave) { $row.Wave = $Wave }
        if ($Commit) { $row.Commit = $Commit }
    }
    [void](Add-WfHistory @row)
}

$brief = $null; $waveName = $null
if ($next -eq 'implement.phase' -and $openWave -and -not $halted) {
    $waveName = $openWave.wave
    $brief = try { (& (Join-Path $PSScriptRoot 'New-WaveBrief.ps1') -FeatureDir $fd -Wave $waveName | ConvertFrom-Json).brief -replace '\\', '/' } catch { "failed: $($_.Exception.Message)" }
}
$cfg = Get-WfConfig
$lastStep = $wf.pipeline_steps | Where-Object { $_.id -eq $last } | Select-Object -First 1
$boundary = -not $halted -and $lastStep -and $lastStep.kind -eq 'human_gate' -and $cfg.Contains('session_boundaries') -and $cfg.session_boundaries -contains $next

[ordered]@{
    phase         = $phases -join ','
    next          = $next
    gate          = if ($gates.Count) { "$($gates -join ',')=$GateStatus" } else { $null }
    stale_gates   = @($rev.stale_gates)
    over_limit    = @('spec.md', 'plan.md', 'tasks.md' | ForEach-Object { Get-WfOverLimit (Join-Path $fd $_) } | Where-Object { $_ })
    wave          = $waveName
    brief         = $brief
    fresh_session = [bool]$boundary
} | ConvertTo-Json -Depth 4 -Compress
