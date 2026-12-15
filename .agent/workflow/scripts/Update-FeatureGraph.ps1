<#
.SYNOPSIS
  Brings the graphify graph of each scope (config.json graphify.scopes, default src) up to date.
  - With -FeatureDir: updates the feature worktree's graph. Run it after a commit that changed code under a scope.
  - Without it: updates the checkout that contains -RepoRoot (default: the current directory's main checkout).
  - -Build: when a scope has no graph yet, build it offline (graphify extract . --code-only). Use it on the main checkout.
  Exit 0 unless a scope failed; graphify missing from PATH is reported as graphify_not_on_path with exit 0.
.EXAMPLE
  ./Update-FeatureGraph.ps1 -Build                              # main checkout: first build, later refresh
  ./Update-FeatureGraph.ps1 -FeatureDir specs/wsa-09-posting-dll  # after a wave commit in the worktree
#>
[CmdletBinding()]
param([string]$FeatureDir, [string]$RepoRoot, [switch]$Build)
#Requires -Version 7.2
Import-Module (Join-Path $PSScriptRoot 'WorkflowLib.psm1') -Force
$ErrorActionPreference = 'Stop'

if ($FeatureDir -or (-not $RepoRoot -and $env:WSA_FEATURE_DIR)) {
    $fd = Resolve-WfFeatureDir $FeatureDir
    $target = (Read-WfJson (Join-Path $fd 'workflow.json')).worktree
} else {
    $target = if ($RepoRoot) { (git -C $RepoRoot rev-parse --show-toplevel).Trim() } else { Get-MainRepoRoot }
}
if (-not (Get-WfGraphifyConfig).enabled) {
    [ordered]@{ repo_root = $target; status = 'disabled'; scopes = @() } | Out-WfJson
    return
}
$scopes = @(Update-WfGraph -RepoRoot $target -Build:$Build)
$failed = @($scopes | Where-Object { $_.status -like '*_failed' })
$overall = if ($failed.Count) { 'failed' } elseif (@($scopes | Where-Object status -eq 'graphify_not_on_path').Count) { 'graphify_not_on_path' } else { 'ok' }
[ordered]@{ repo_root = ($target -replace '\\', '/'); status = $overall; scopes = $scopes } | Out-WfJson
if ($failed.Count) { exit 1 }
