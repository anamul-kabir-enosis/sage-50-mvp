<#
.SYNOPSIS
  Called by the pre-push hook (.agent/hooks/pre-push). For each pushed wsa-nn-* branch that has a FEATURE_DIR, requires
  that tech_lead_review and the final verify passed for the pushed code, at every risk tier. Exit 1 refuses the push.
  Branches without a feature folder (hand-made fixes, archived features) are not checked.
  -Refs: the hook's stdin lines "<local ref> <local sha> <remote ref> <remote sha>", joined with ';'.
#>
[CmdletBinding()]
param([string]$Refs)
#Requires -Version 7.2
Import-Module (Join-Path $PSScriptRoot 'WorkflowLib.psm1') -Force
$ErrorActionPreference = 'Stop'

$cfg = Get-WfConfig
$root = Get-MainRepoRoot
$refused = $false
foreach ($line in @($Refs -split ';' | Where-Object { $_.Trim() })) {
    $localRef, $sha, $remoteRef, $null = $line.Trim() -split '\s+'
    if ($sha -match '^0+$' -or $remoteRef -notmatch '^refs/heads/(wsa-\d{2}-.+)$') { continue }
    $branch = $Matches[1]
    $fd = Join-Path $root (Join-Path $cfg.feature_dir_root $branch)
    if (-not (Test-Path -LiteralPath (Get-WorkflowPath $fd))) { continue }
    $problems = @(Get-WfReleaseProblems -FeatureDir $fd -Head $sha)
    if ($problems) {
        $refused = $true
        [Console]::Error.WriteLine("wsa-feature: push of $branch refused:")
        $problems | ForEach-Object { [Console]::Error.WriteLine("  - $_") }
    }
}
if ($refused) { [Console]::Error.WriteLine('Run the missing step, or (operator only) push with --no-verify.'); exit 1 }
exit 0
