<#
.SYNOPSIS
  Adds/replaces (by id), removes, clears or validates workflow.json -> pipeline_short_circuits.
  -Set upserts the named circuits and keeps the others. Separate several circuits with `;` (`pwsh -File` passes one string).
.EXAMPLE
  ./Set-PipelineShortCircuits.ps1 -Set 'discovery-write:discovery.specify,discovery.clarify,discovery.strategic_analysis'
  ./Set-PipelineShortCircuits.ps1 -Set 'design-plan-detect:design.plan,design.test_infra_detect;execution-tasks-scope:execution.tasks,execution.unit_test_scope'
  ./Set-PipelineShortCircuits.ps1 -Remove discovery-write
  ./Set-PipelineShortCircuits.ps1 -Clear
  ./Set-PipelineShortCircuits.ps1 -ValidateOnly
#>
[CmdletBinding(DefaultParameterSetName = 'Validate')]
param(
    [string]$FeatureDir,
    [Parameter(ParameterSetName = 'Set', Mandatory)][string[]]$Set,
    [Parameter(ParameterSetName = 'Remove', Mandatory)][string[]]$Remove,
    [Parameter(ParameterSetName = 'Clear', Mandatory)][switch]$Clear,
    [Parameter(ParameterSetName = 'Validate')][switch]$ValidateOnly
)
#Requires -Version 7.2
Import-Module (Join-Path $PSScriptRoot 'WorkflowLib.psm1') -Force
$ErrorActionPreference = 'Stop'

$fd = Resolve-WfFeatureDir $FeatureDir
$path = Join-Path $fd 'workflow.json'
$wf = Read-WfJson $path
$circuits = @($wf.pipeline_short_circuits)
if ($PSCmdlet.ParameterSetName -eq 'Set') {
    $specs = @($Set | ForEach-Object { $_ -split ';' } | ForEach-Object { $_.Trim() } | Where-Object { $_ })
    $new = foreach ($spec in $specs) {
        if ($spec -notmatch '^([\w.-]+):(.+)$') { throw "Bad -Set value '$spec' (expected id:step,step)" }
        [ordered]@{ id = $Matches[1]; step_ids = @($Matches[2] -split ',' | ForEach-Object { $_.Trim() } | Where-Object { $_ }) }
    }
    $newIds = @($new | ForEach-Object { $_.id })
    $circuits = @(@($circuits | Where-Object { $newIds -notcontains $_.id }) + @($new))
    $circuits = @(Remove-WfDisabledFromCircuits -Steps $wf.pipeline_steps -Circuits $circuits)
} elseif ($PSCmdlet.ParameterSetName -eq 'Remove') {
    $ids = @($Remove | ForEach-Object { $_ -split ',' } | ForEach-Object { $_.Trim() })
    $circuits = @($circuits | Where-Object { $ids -notcontains $_.id })
} elseif ($Clear) { $circuits = @() }

$errors = @(Test-WfShortCircuits -Steps $wf.pipeline_steps -Circuits $circuits)
if (-not $errors -and $PSCmdlet.ParameterSetName -ne 'Validate') {
    $wf.pipeline_short_circuits = $circuits
    Write-WfJson $wf $path
}
[ordered]@{ ok = ($errors.Count -eq 0); written = (-not $errors -and $PSCmdlet.ParameterSetName -ne 'Validate'); errors = $errors; short_circuits = $circuits } | Out-WfJson
if ($errors) { exit 1 }
