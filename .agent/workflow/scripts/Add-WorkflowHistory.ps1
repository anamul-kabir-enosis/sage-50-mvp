<# Appends {phase, completed_at, skill, gate_status?, wave?, commit?} to history; optionally moves current_phase / status.
   -Wave/-Commit also record implement.completed_waves / implement.commits. #>
[CmdletBinding()]
param(
    [string]$FeatureDir,
    [Parameter(Mandatory)][string]$Phase,
    [string]$Skill = 'parent',
    [string]$GateStatus,
    [string]$SetCurrentPhase,
    [ValidateSet('', 'pending', 'in_progress', 'blocked', 'completed', 'stopped')][string]$Status = '',
    [string]$Wave,
    [string]$Commit
)
#Requires -Version 7.2
Import-Module (Join-Path $PSScriptRoot 'WorkflowLib.psm1') -Force
$ErrorActionPreference = 'Stop'

Add-WfHistory -FeatureDir (Resolve-WfFeatureDir $FeatureDir) -Phase $Phase -Skill $Skill -GateStatus $GateStatus `
    -SetCurrentPhase $SetCurrentPhase -Status $Status -Wave $Wave -Commit $Commit | Out-WfJson
