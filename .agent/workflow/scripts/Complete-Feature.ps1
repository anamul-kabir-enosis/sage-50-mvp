<#
.SYNOPSIS
  release.open_pr. Checks the release gates, owned paths, a clean tree and that nothing but evidence changed after the
  approved HEAD. Writes a draft FEATURE_DIR/pr-body.md from templates/pr-body-template.md when none exists (a worker then
  fills its placeholders). Only with -Push, after the operator approved it in chat: pushes the branch, opens the PR and
  swaps the issue labels. -Push never rewrites pr-body.md.
#>
[CmdletBinding()]
param([string]$FeatureDir, [switch]$Push, [switch]$Draft)
#Requires -Version 7.2
Import-Module (Join-Path $PSScriptRoot 'WorkflowLib.psm1') -Force
$ErrorActionPreference = 'Stop'

$fd = Resolve-WfFeatureDir $FeatureDir
$wf = Read-WfJson (Join-Path $fd 'workflow.json')
$state = Read-WfJson (Join-Path $fd 'workflow-state.json')
$cfg = Get-WfConfig
$key = $wf.ticket_key
$problems = @()

function Get-GateField([string]$Gate, [string]$Field) {
    if ($state.gates.Contains($Gate) -and $state.gates[$Gate].Contains($Field)) { return $state.gates[$Gate][$Field] }
    return $null
}
function Test-GateOff([string]$Gate) { $m = $wf.human_gates[$Gate]; return ($null -eq $m -or $m -eq 'off' -or $m -eq $false) }

# Gates
$tl = Get-GateField 'tech_lead_review' 'status'
if ($tl -notin 'merge_ready', 'merge_ready_with_gaps') { $problems += "tech_lead_review is '$tl' (needs merge_ready or merge_ready_with_gaps)" }
$mr = Get-GateField 'merge_ready' 'status'
if (-not (Test-GateOff 'merge_ready')) {
    $okMr = if ($wf.human_gates.merge_ready -eq 'mandatory') { @('approve') } else { @('approve', 'skip', 'skipped') }
    if ($mr -notin $okMr) { $problems += "merge_ready human gate is '$mr' (mode $($wf.human_gates.merge_ready))" }
}
if ($wf.ui_surface -and -not (Test-GateOff 'ux_acceptance')) {
    $ux = Get-GateField 'ux_acceptance' 'status'
    $okUx = if ($wf.human_gates.ux_acceptance -eq 'mandatory') { @('approve') } else { @('approve', 'skip', 'skipped') }
    if ($ux -notin $okUx) { $problems += "ux_acceptance is '$ux' (mode $($wf.human_gates.ux_acceptance))" }
}

# Tree state
$owned = Test-WfOwnedPaths -FeatureDir $fd
if (-not $owned.ok) { $problems += "owned-path violations: $($owned.violations -join ', ')" }
$dirty = git -C $wf.worktree status --porcelain
if ($dirty) { $problems += 'worktree has uncommitted changes (the step that wrote them must commit them)' }

# Nothing but evidence may change after the approved HEAD (merge_ready when it ran, else tech_lead_review).
$approvedSha = if ($mr -eq 'approve') { Get-GateField 'merge_ready' 'bound_revision' } else { Get-GateField 'tech_lead_review' 'bound_revision' }
if ($approvedSha) {
    git -C $wf.worktree merge-base --is-ancestor $approvedSha HEAD 2>$null
    if ($LASTEXITCODE -ne 0) { $problems += "approved commit $approvedSha is not an ancestor of HEAD (history rewritten after approval)" }
    else {
        $after = @(git -C $wf.worktree diff --name-only $approvedSha HEAD | Where-Object { $_ })
        $evidenceRx = '^docs/(evidence/' + [regex]::Escape($key) + '/|traceability/' + [regex]::Escape($key) + '\.md$)'
        $late = @($after | Where-Object { $_ -notmatch $evidenceRx })
        if ($late) { $problems += "files changed after approval at $($approvedSha.Substring(0, 8)): $($late -join ', ') - re-run tech_lead_review / merge_ready" }
    }
} else { $problems += 'no approved HEAD recorded on merge_ready or tech_lead_review (bound_revision missing)' }

# PR body: draft once from the template, never overwrite.
$title = "$key - $($wf.title)"
$bodyPath = Join-Path $fd 'pr-body.md'
if (-not (Test-Path $bodyPath)) {
    $tpl = Get-Content (Join-Path (Get-WfRoot) 'templates/pr-body-template.md') -Raw -Encoding utf8
    $tpl = $tpl -replace '(?s)^<!--.*?-->\s*', ''
    $tpl = $tpl.Replace('#[issue]', "#$($wf.issue_number)").Replace('WSA-[nn]', $key)
    [System.IO.File]::WriteAllText($bodyPath, $tpl, [System.Text.UTF8Encoding]::new($false))
}
$body = Get-Content $bodyPath -Raw -Encoding utf8
# Placeholders look like "[text]" that is not a checkbox ("[ ]", "[x]") and not a markdown link ("[text](url)").
$placeholders = @([regex]::Matches($body, '(?<![\]\w])\[(?![ xX]\])[^\]\r\n]+\](?!\()') | ForEach-Object { $_.Value } | Select-Object -Unique)
if ($placeholders) { $problems += "pr-body.md has unfilled placeholders: $($placeholders[0..([Math]::Min(4, $placeholders.Count - 1))] -join ' ')" }
if ($body -notmatch "(?m)^Closes #$($wf.issue_number)\b") { $problems += "pr-body.md lacks 'Closes #$($wf.issue_number)'" }

$evidence = @(Get-ChildItem (Join-Path $wf.worktree "docs/evidence/$key") -File -Recurse -ErrorAction SilentlyContinue)
$result = [ordered]@{
    ready = ($problems.Count -eq 0); problems = $problems; title = $title; body_path = $bodyPath
    evidence_files = $evidence.Count; pushed = $false; pr_url = $null
}
if ($Push) {
    if ($problems) { $result | Out-WfJson; exit 1 }
    git -C $wf.worktree push -u origin $wf.branch 2>&1 | Write-Host
    if ($LASTEXITCODE) { throw 'git push failed' }
    $ghArgs = @('pr', 'create', '--repo', $cfg.github_repo, '--base', $wf.base_branch, '--head', $wf.branch, '--title', $title, '--body-file', $bodyPath)
    if ($Draft) { $ghArgs += '--draft' }
    $prOut = gh @ghArgs 2>&1
    if ($LASTEXITCODE) { throw "gh pr create failed (branch is pushed): $($prOut -join ' ')" }
    $result.pushed = $true
    # stderr lines arrive as ErrorRecords, which ConvertTo-Json walks for many minutes: keep only a stdout string.
    $result.pr_url = $prOut | Where-Object { $_ -is [string] -and $_ -match '^https://\S+/pull/\d+\s*$' } | Select-Object -Last 1
    gh issue edit $wf.issue_number --repo $cfg.github_repo --add-label $cfg.labels.review --remove-label $cfg.labels.in_progress 2>&1 | Out-Null
    if ($LASTEXITCODE) { Write-Warning 'PR opened, but the issue labels were not updated.' }
}
$result | Out-WfJson
