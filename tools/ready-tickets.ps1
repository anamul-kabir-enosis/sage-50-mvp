<#
.SYNOPSIS
Moves blocked tickets whose dependencies are closed from status:blocked to agent:ready.

.DESCRIPTION
Reads every open issue labelled status:blocked, finds its Depends-on value and checks the state
of each dependency. An issue is ready when its value is "none" or every dependency is closed.

Depends-on shapes, first readable match wins (a value with a #<n> number or "none"; other matches are skipped):
- the board line "> **Depends on:** #2, #5", cut at the Blocks label that may follow on the same line;
- the issue-form section "### Depends on" followed by "none" or "#3, #5".

Read phase: gh auth status, the blocked-issue list, the issue-state list and, in live mode, the
agent:ready label check. Any read failure exits 2 before any write.
Write phase (live mode only): per ready issue, in ascending number, first
"gh issue edit <n> --add-label agent:ready", then, only if that succeeded,
"gh issue edit <n> --remove-label status:blocked". The run stops at the first failed call.

Output: a "ready-tickets mode=<dry-run|live>" header, one "#<n> <decision> | <title> | <detail>"
line per issue, a "summary:" line and, in live mode, the "write #<n> ..." lines and a "writes:"
line. The repository slug and URLs are never printed.

.PARAMETER Repo
The repository as owner/repo. Required; checked in the body, so a missing value never prompts.

.PARAMETER DryRun
Read phase only. Prints the same decisions and edits no issue.

.EXAMPLE
pwsh -NoProfile -File tools/ready-tickets.ps1 -Repo <owner/repo> -DryRun

.NOTES
Requires PowerShell 7.2+ and the GitHub CLI (gh) on PATH.

Exit codes:
  0  Run completed (also when issues are unparseable, blocked by a not-found issue, or none is ready).
  1  Invalid arguments: -Repo missing, empty or not owner/repo.
  2  Pre-flight or read failure: gh missing or not authenticated, repository not accessible,
     list failed, list at the 1000-item cap, or (live) the agent:ready label missing. No label changed.
  3  A label write failed. Issues reported applied or partial were changed; re-run to converge.

Manual rollback of a wrong unblock:
  gh issue edit <n> --repo <owner/repo> --add-label status:blocked --remove-label agent:ready
#>
#Requires -Version 7.2
param(
    [string]$Repo,
    [switch]$DryRun
)

$ErrorActionPreference = 'Continue'

$listLimit = 1000

function Write-ToolError {
    param([string]$Message)
    Write-Error -Message "ready-tickets: $Message" -ErrorAction Continue
}

function Get-SafeText {
    param([string]$Text)
    $clean = $Text
    if ($Repo) {
        $clean = [regex]::Replace($clean, [regex]::Escape($Repo), '<owner/repo>', 'IgnoreCase')
    }
    $clean = [regex]::Replace($clean, 'https?://\S+', '<url>')
    ($clean -replace '\s+', ' ').Trim()
}

function Invoke-Gh {
    param([string[]]$Arguments)
    $global:LASTEXITCODE = 0
    try {
        $records = & gh @Arguments 2>&1
    }
    catch [System.Management.Automation.CommandNotFoundException] {
        Write-ToolError 'GitHub could not be queried: the GitHub CLI (gh) is not on PATH. Install gh, run gh auth login, then re-run.'
        exit 2
    }
    $code = $global:LASTEXITCODE
    $stdout = @($records | Where-Object { $_ -isnot [System.Management.Automation.ErrorRecord] } | ForEach-Object { "$_" })
    $stderr = @($records | Where-Object { $_ -is [System.Management.Automation.ErrorRecord] } | ForEach-Object { "$_" })
    [pscustomobject]@{
        Success = ($code -eq 0)
        Stdout  = ($stdout -join "`n")
        Message = Get-SafeText (@($stderr + $stdout) -join ' ')
    }
}

function Get-GhList {
    param([string[]]$Arguments, [string]$What)
    $call = Invoke-Gh -Arguments $Arguments
    if (-not $call.Success) {
        Write-ToolError "GitHub could not be queried: listing $What failed: $($call.Message). Check -Repo and your access to the repository."
        exit 2
    }
    try {
        $items = @($call.Stdout | ConvertFrom-Json -ErrorAction Stop | Write-Output)
    }
    catch {
        Write-ToolError "GitHub could not be queried: the $What list is not valid JSON. Check -Repo and the gh version."
        exit 2
    }
    if ($items.Count -ge $listLimit) {
        Write-ToolError "the $What list returned $listLimit items: more than 999 issues; not all examined. No label changed."
        exit 2
    }
    , $items
}

function Get-DependsOn {
    param([AllowEmptyString()][string]$Body)

    $candidates = [System.Collections.Generic.List[string]]::new()
    foreach ($line in ($Body -split '\r?\n')) {
        $label = [regex]::Match($line, '^\s*(>\s*)?(\*\*)?Depends\s+on:?(\*\*)?:?\s*', 'IgnoreCase')
        if ($label.Success) {
            $rest = $line.Substring($label.Length)
            $blocks = [regex]::Match($rest, '\s*[\u00B7|]?\s*(\*\*)?Blocks\b', 'IgnoreCase')
            if ($blocks.Success) {
                $rest = $rest.Substring(0, $blocks.Index)
            }
            $candidates.Add($rest.Trim())
        }
    }

    $section = [regex]::Match($Body, '(?ms)^###[ \t]+Depends on[ \t]*\r?$(.*?)(?=^###[ \t]|\z)', 'IgnoreCase')
    if ($section.Success) {
        $candidates.Add($section.Groups[1].Value.Trim())
    }

    if ($candidates.Count -eq 0) {
        return [pscustomobject]@{ Parsed = $false; Numbers = @(); Detail = 'no Depends on line' }
    }

    # A line-start match without a readable value (for example prose) does not stop the scan.
    foreach ($candidate in $candidates) {
        $numbers = @([regex]::Matches($candidate, '#(\d+)') | ForEach-Object { [int]$_.Groups[1].Value } | Sort-Object -Unique)
        if ($numbers.Count -gt 0) {
            return [pscustomobject]@{ Parsed = $true; Numbers = $numbers; Detail = $null }
        }
        if ($candidate -match '^(?i)none\b') {
            return [pscustomobject]@{ Parsed = $true; Numbers = @(); Detail = $null }
        }
    }

    $value = $candidates[0]
    $shown = Get-SafeText $value
    if ($shown.Length -gt 40) {
        $shown = $shown.Substring(0, 40)
    }
    [pscustomobject]@{ Parsed = $false; Numbers = @(); Detail = "Depends on value not readable: '$shown'" }
}

# Arguments
if ([string]::IsNullOrWhiteSpace($Repo) -or $Repo -notmatch '^[A-Za-z0-9_.-]+/[A-Za-z0-9_.-]+$') {
    Write-ToolError 'invalid argument -Repo: pass the repository as owner/repo, for example -Repo example-owner/example-repo.'
    exit 1
}

# Read phase
$auth = Invoke-Gh -Arguments @('auth', 'status')
if (-not $auth.Success) {
    Write-ToolError 'GitHub could not be queried: gh is not authenticated. Run gh auth login (or set GH_TOKEN), then re-run. No label changed.'
    exit 2
}

$blocked = Get-GhList -What 'blocked issue' -Arguments @(
    'issue', 'list', '--repo', $Repo, '--state', 'open', '--label', 'status:blocked',
    '--limit', "$listLimit", '--json', 'number,title,body')
$allIssues = Get-GhList -What 'issue state' -Arguments @(
    'issue', 'list', '--repo', $Repo, '--state', 'all', '--limit', "$listLimit", '--json', 'number,state')

$states = @{}
foreach ($item in $allIssues) {
    $states[[int]$item.number] = "$($item.state)".ToUpperInvariant()
}

if (-not $DryRun) {
    $labels = Get-GhList -What 'label' -Arguments @('label', 'list', '--repo', $Repo, '--search', 'agent:ready', '--json', 'name')
    if (-not ($labels | Where-Object { "$($_.name)" -ceq 'agent:ready' })) {
        Write-ToolError 'the label agent:ready does not exist in the repository: create the label agent:ready, then re-run. No label changed.'
        exit 2
    }
}

# Decisions
$decisions = foreach ($issue in ($blocked | Sort-Object { [int]$_.number })) {
    $number = [int]$issue.number
    $depends = Get-DependsOn -Body "$($issue.body)"
    if (-not $depends.Parsed) {
        $decision = 'unparseable'
        $detail = $depends.Detail
    }
    elseif ($depends.Numbers.Count -eq 0) {
        $decision = 'unblock'
        $detail = 'depends on: none'
    }
    else {
        $open = @($depends.Numbers | Where-Object { $states[$_] -ne 'CLOSED' })
        if ($open.Count -eq 0) {
            $decision = 'unblock'
            $detail = 'depends on: ' + (($depends.Numbers | ForEach-Object { "#$_ (closed)" }) -join ', ')
        }
        else {
            $decision = 'still blocked'
            $detail = 'blocked by: ' + (($open | ForEach-Object {
                        $state = if ($states.ContainsKey($_)) { $states[$_].ToLowerInvariant() } else { 'not found' }
                        "#$_ ($state)"
                    }) -join ', ')
        }
    }
    [pscustomobject]@{ Number = $number; Title = (Get-SafeText "$($issue.title)"); Decision = $decision; Detail = $detail }
}
$decisions = @($decisions)

$mode = if ($DryRun) { 'dry-run' } else { 'live' }
Write-Output "ready-tickets mode=$mode"
foreach ($d in $decisions) {
    Write-Output "#$($d.Number) $($d.Decision) | $($d.Title) | $($d.Detail)"
}
$unblock = @($decisions | Where-Object Decision -EQ 'unblock')
$stillBlocked = @($decisions | Where-Object Decision -EQ 'still blocked').Count
$unparseable = @($decisions | Where-Object Decision -EQ 'unparseable').Count
Write-Output "summary: examined=$($decisions.Count) unblock=$($unblock.Count) still-blocked=$stillBlocked unparseable=$unparseable"

if ($DryRun) {
    exit 0
}

# Write phase
$applied = 0; $partial = 0; $failed = 0; $notAttempted = 0
$failure = $null
foreach ($d in $unblock) {
    $n = "$($d.Number)"
    if ($failure) {
        Write-Output "write #$n not attempted"
        $notAttempted++
        continue
    }
    $add = Invoke-Gh -Arguments @('issue', 'edit', $n, '--repo', $Repo, '--add-label', 'agent:ready')
    if (-not $add.Success) {
        Write-Output "write #$n failed | agent:ready NOT added: $($add.Message)"
        $failed++
        $failure = "write failed for #${n}: gh issue edit $n --add-label agent:ready: $($add.Message)"
        continue
    }
    $remove = Invoke-Gh -Arguments @('issue', 'edit', $n, '--repo', $Repo, '--remove-label', 'status:blocked')
    if (-not $remove.Success) {
        Write-Output "write #$n partial | agent:ready added, status:blocked NOT removed: $($remove.Message)"
        $partial++
        $failure = "write failed for #${n}: gh issue edit $n --remove-label status:blocked: $($remove.Message)"
        continue
    }
    Write-Output "write #$n applied | agent:ready added, status:blocked removed"
    $applied++
}
Write-Output "writes: applied=$applied partial=$partial failed=$failed not-attempted=$notAttempted"

if ($failure) {
    Write-ToolError "$failure. The run stopped; issues reported applied or partial were changed. Fix the cause and re-run to converge."
    exit 3
}
exit 0
