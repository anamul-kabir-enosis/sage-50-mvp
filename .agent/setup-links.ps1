<#
.SYNOPSIS
  One-time (idempotent) setup: point .claude/{skills,commands,agents} at the shared .agent/ folder with directory junctions.
  New-FeatureWorktree.ps1 runs this inside every new worktree.
.EXAMPLE
  pwsh -File .agent/setup-links.ps1
#>
[CmdletBinding()]
param([string]$Root = (Split-Path -Parent $PSScriptRoot))
#Requires -Version 7.2
$ErrorActionPreference = 'Stop'

$agent = Join-Path $Root '.agent'
if (-not (Test-Path $agent)) { throw "No .agent folder under $Root" }

function Set-Junction([string]$Link, [string]$Target) {
    $parent = Split-Path -Parent $Link
    New-Item -ItemType Directory -Force -Path $parent | Out-Null
    if (Test-Path $Link) {
        $item = Get-Item $Link -Force
        if ($item.LinkType -in 'Junction', 'SymbolicLink') {
            if ((@($item.Target)[0] -replace '\\$', '') -eq ($Target -replace '\\$', '')) { return "ok      $Link" }
            $item.Delete()
        } else {
            throw "$Link exists and is a real folder. Move its content into $Target, delete it, and re-run."
        }
    }
    New-Item -ItemType Junction -Path $Link -Target $Target | Out-Null
    return "linked  $Link -> $Target"
}

$out = @()
foreach ($sub in 'skills', 'commands', 'agents') {
    $out += Set-Junction (Join-Path $Root ".claude/$sub") (Join-Path $agent $sub)
}
$out
