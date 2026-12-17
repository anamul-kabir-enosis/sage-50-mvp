<#
.SYNOPSIS
  One-time (idempotent) setup: point .claude/{skills,commands,agents} at the shared .agent/ folder with directory junctions,
  and install .agent/hooks/pre-push, which refuses to push a feature branch without its review and final verify.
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

# The pre-push hook is per clone: worktrees share the main checkout's .git/hooks. A foreign hook is never replaced.
$hookSource = Join-Path $agent 'hooks/pre-push'
$common = git -C $Root rev-parse --path-format=absolute --git-common-dir 2>$null
if ($common -and (Test-Path $hookSource)) {
    $hook = Join-Path $common 'hooks/pre-push'
    $text = [System.IO.File]::ReadAllText($hookSource) -replace "`r`n", "`n"   # sh needs LF
    $custom = git -C $Root config core.hooksPath
    if ($custom) { $out += "skipped pre-push hook: core.hooksPath is '$custom'. Call .agent/hooks/pre-push from there." }
    elseif ((Test-Path $hook) -and [System.IO.File]::ReadAllText($hook) -notmatch 'wsa-feature pre-push check') { $out += "skipped pre-push hook: $hook is not ours. Call .agent/hooks/pre-push from it." }
    elseif ((Test-Path $hook) -and [System.IO.File]::ReadAllText($hook) -eq $text) { $out += "ok      $hook" }
    else {
        New-Item -ItemType Directory -Force -Path (Split-Path -Parent $hook) | Out-Null
        [System.IO.File]::WriteAllText($hook, $text, [System.Text.UTF8Encoding]::new($false))
        $out += "hook    $hook"
    }
}
$out
