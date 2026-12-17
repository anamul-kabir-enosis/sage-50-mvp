<# Prints {wave, open, brief}: the first phase of tasks.md with open tasks and its freshly written wave brief.
   For resume, and after a wave that stopped. Changes no state. wave is null when every task is done. #>
[CmdletBinding()]
param([string]$FeatureDir)
#Requires -Version 7.2
Import-Module (Join-Path $PSScriptRoot 'WorkflowLib.psm1') -Force
$ErrorActionPreference = 'Stop'

$fd = Resolve-WfFeatureDir $FeatureDir
$w = Get-WfWaves $fd | Where-Object { $_.open -gt 0 } | Select-Object -First 1
if (-not $w) { [ordered]@{ wave = $null; open = 0; brief = $null } | ConvertTo-Json -Compress; return }
$brief = (& (Join-Path $PSScriptRoot 'New-WaveBrief.ps1') -FeatureDir $fd -Wave $w.wave | ConvertFrom-Json).brief -replace '\\', '/'
[ordered]@{ wave = $w.wave; open = $w.open; brief = $brief } | ConvertTo-Json -Compress
