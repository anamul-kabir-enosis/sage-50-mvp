<#
.SYNOPSIS
  Replaces SpecKit's check-prerequisites. Resolves FEATURE_DIR and the conventional artifact paths, lists
  AVAILABLE_DOCS, and fails with an actionable message when a required artifact is missing.
.EXAMPLE
  ./Get-FeaturePrerequisites.ps1 -PathsOnly
  ./Get-FeaturePrerequisites.ps1 -FeatureDir specs/wsa-09-inventory-item-maintenance -RequirePlan -RequireTasks
#>
[CmdletBinding()]
param(
    [string]$FeatureDir,
    [switch]$PathsOnly,
    [switch]$RequireSpec,
    [switch]$RequirePlan,
    [switch]$RequireTasks
)
#Requires -Version 7.2
Import-Module (Join-Path $PSScriptRoot 'WorkflowLib.psm1') -Force
$ErrorActionPreference = 'Stop'

$fd = Resolve-WfFeatureDir $FeatureDir
$p = { param($n) "$fd/$n" }
$out = [ordered]@{
    FEATURE_DIR  = $fd
    FEATURE_SPEC = & $p 'spec.md'
    IMPL_PLAN    = & $p 'plan.md'
    TASKS        = & $p 'tasks.md'
    CONSTITUTION = ((Join-Path (Split-Path (Get-WfRoot) -Parent) 'constitution.md') -replace '\\', '/')
    WORKFLOW     = & $p 'workflow.json'
    CONTEXT_PACK = & $p 'context-pack.md'
}
if (Test-Path $out.WORKFLOW) {
    $wf = Read-WfJson $out.WORKFLOW
    $out.BRANCH = $wf.branch; $out.WORKTREE = $wf.worktree; $out.TICKET_KEY = $wf.ticket_key; $out.ISSUE = $wf.issue_number
}
if (-not $PathsOnly) {
    $docs = @()
    foreach ($n in 'spec.md', 'plan.md', 'research.md', 'data-model.md', 'quickstart.md', 'tasks.md', 'test-profile.md', 'acceptance-tests.md', 'test-infra-proposal.md') {
        if (Test-Path (& $p $n)) { $docs += $n }
    }
    if ((Test-Path (& $p 'contracts')) -and (Get-ChildItem (& $p 'contracts') -File -ErrorAction SilentlyContinue)) { $docs += 'contracts/' }
    $out.AVAILABLE_DOCS = $docs
    $out.CHECKLISTS = @(Get-ChildItem (& $p 'checklists') -Filter *.md -File -ErrorAction SilentlyContinue | ForEach-Object Name)
}
$missing = @()
if ($RequireSpec -and -not (Test-Path $out.FEATURE_SPEC)) { $missing += 'spec.md missing: run sdd-specify first.' }
if ($RequirePlan -and -not (Test-Path $out.IMPL_PLAN)) { $missing += 'plan.md missing: run sdd-plan first.' }
if ($RequireTasks -and -not (Test-Path $out.TASKS)) { $missing += 'tasks.md missing: run sdd-tasks first.' }
if ($missing) { [Console]::Error.WriteLine(($missing -join "`n")); $out | Out-WfJson; exit 1 }
$out | Out-WfJson
