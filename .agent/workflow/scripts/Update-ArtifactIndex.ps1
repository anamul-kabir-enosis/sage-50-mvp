<# Rewrites the generated "## Index" section (headings + ID ranges) at the end of a markdown artifact. Idempotent. #>
[CmdletBinding()]
param([Parameter(Mandatory)][string[]]$Path)
#Requires -Version 7.2
Import-Module (Join-Path $PSScriptRoot 'WorkflowLib.psm1') -Force
$ErrorActionPreference = 'Stop'

foreach ($p in @($Path | ForEach-Object { $_ -split ',' } | ForEach-Object { $_.Trim() } | Where-Object { $_ })) {
    $n = Write-WfArtifactIndex -Path $p
    "indexed $p ($n headings)"
}
