<# Toggles pipeline_steps[].enabled (e.g. at workflow_approve), prunes short circuits, re-validates. #>
[CmdletBinding()]
param([string]$FeatureDir, [string[]]$Enable = @(), [string[]]$Disable = @())
#Requires -Version 7.2
Import-Module (Join-Path $PSScriptRoot 'WorkflowLib.psm1') -Force
$ErrorActionPreference = 'Stop'

# `pwsh -File ... -Enable a,b` passes the single string "a,b"; split it.
$Enable = @($Enable | ForEach-Object { $_ -split ',' } | ForEach-Object { $_.Trim() } | Where-Object { $_ })
$Disable = @($Disable | ForEach-Object { $_ -split ',' } | ForEach-Object { $_.Trim() } | Where-Object { $_ })
$fd = Resolve-WfFeatureDir $FeatureDir
$path = Join-Path $fd 'workflow.json'
$wf = Read-WfJson $path
$known = @($wf.pipeline_steps | ForEach-Object { $_.id })
$unknown = @($Enable + $Disable | Where-Object { $known -notcontains $_ })
if ($unknown) { throw "Unknown step id(s): $($unknown -join ', ')" }
foreach ($s in $wf.pipeline_steps) {
    if ($Enable -contains $s.id) { $s.enabled = $true }
    if ($Disable -contains $s.id) { $s.enabled = $false }
}
$wf.pipeline_short_circuits = @(Remove-WfDisabledFromCircuits -Steps $wf.pipeline_steps -Circuits $wf.pipeline_short_circuits)
$errors = @(Test-WfShortCircuits -Steps $wf.pipeline_steps -Circuits $wf.pipeline_short_circuits)
if ($errors) { throw "Short-circuit validation failed: $($errors -join '; ')" }
Write-WfJson $wf $path
[ordered]@{
    enabled        = @($wf.pipeline_steps | Where-Object { $_.enabled } | ForEach-Object { $_.id })
    short_circuits = $wf.pipeline_short_circuits
} | Out-WfJson
