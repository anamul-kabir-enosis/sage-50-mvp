<#
.SYNOPSIS
  Writes a short brief for one implement wave so the worker does not re-read spec.md, tasks.md, plan.md and acceptance-tests.md:
  the wave's task slice, its file list, the matching acceptance rows, the Gherkin of those scenarios from spec.md (the only copy), and the plan sections that mention those files or types.
  -Wave: "Phase 3", "3", or "US1". Output: FEATURE_DIR/.scratchpad/wave-briefs/<wave>.md (never committed). Prints one JSON line.
#>
[CmdletBinding()]
param(
    [string]$FeatureDir,
    [Parameter(Mandatory)][string]$Wave,
    [int]$MaxPlanChars = 6000,
    [int]$MaxSectionChars = 1800
)
#Requires -Version 7.2
Import-Module (Join-Path $PSScriptRoot 'WorkflowLib.psm1') -Force
$ErrorActionPreference = 'Stop'

function Get-MdSections([string]$Text) {
    $text2 = [regex]::Replace($Text, '(?ms)^## Index\b.*\z', '')
    $parts = [regex]::Split($text2, '(?m)^(?=#{2,3}\s)')
    foreach ($p in $parts) {
        if ($p -match '^(#{2,3})\s+(.+?)\s*\r?\n') { [pscustomobject]@{ Level = $Matches[1].Length; Heading = $Matches[2]; Body = $p.TrimEnd() } }
    }
}

# One entry per scenario in the ```gherkin blocks of spec.md. Background is the shared Given of the same block (= the same story).
function Get-SpecScenarios([string]$Text) {
    $n = 0
    foreach ($block in [regex]::Matches($Text, '(?ms)^\s*```gherkin[^\n]*\n(.*?)^\s*```')) {
        $n++; $background = ''; $cur = @(); $tags = @(); $kind = ''; $found = @()
        $close = { if ($kind -eq 'scenario') { $found += , ($cur -join "`n").TrimEnd() } elseif ($kind -eq 'background') { $background = ($cur -join "`n").TrimEnd() } }
        foreach ($l in ($block.Groups[1].Value -split "`r?`n")) {
            if ($l -match '^\s*@\S') { . $close; $kind = ''; $cur = @(); $tags += $l; continue }
            if ($l -match '^\s*(Scenario|Background)\b[^:]*:') {
                $k = $Matches[1].ToLower(); . $close; $kind = $k; $cur = @($tags) + $l; $tags = @(); continue
            }
            if ($kind) { $cur += $l }
        }
        . $close
        foreach ($t in $found) {
            $title = ($t -split "`n" | Where-Object { $_ -match '^\s*Scenario' } | Select-Object -First 1)
            if ($title -match '\bUS\d+-AC\d+\b') { [pscustomobject]@{ Id = $Matches[0]; Block = $n; Background = $background; Text = $t } }
        }
    }
}

$fd = Resolve-WfFeatureDir $FeatureDir
$wf = Read-WfJson (Get-WorkflowPath $fd)
$tasksPath = Join-Path $fd 'tasks.md'
if (-not (Test-Path $tasksPath)) { throw 'tasks.md is missing: run the tasks step first.' }

# ---- the wave's task slice (level-2 phase section, with its ### sub-sections)
$tasksText = [regex]::Replace((Get-Content $tasksPath -Raw -Encoding utf8), '(?ms)^## Index\b.*\z', '')
$phaseSecs = [regex]::Split($tasksText, '(?m)^(?=## )') | Where-Object { $_ -match '^## ' }
$w = $Wave.Trim()
$slice = $null
foreach ($s in $phaseSecs) {
    $head = ($s -split "`n", 2)[0]
    if ($w -match '^(?i)(phase\s*)?(\d+)$' -and $head -match "^##\s+Phase\s+$($Matches[2])\b") { $slice = $s; break }
    if ($w -match '^(?i)US(\d+)$' -and $head -match "(?i)^##\s+Phase\s+\d+:\s+User Story\s+$($w.Substring(2))\b") { $slice = $s; break }
    if ($head -match [regex]::Escape($w)) { $slice = $s; break }
}
if (-not $slice) { throw "Wave '$Wave' not found in tasks.md headings." }
$slice = $slice.TrimEnd()

$taskLines = @($slice -split "`r?`n" | Where-Object { $_ -match '^\s*- \[[ xX]\]\s+T\d+' })
$open = @($taskLines | Where-Object { $_ -match '^\s*- \[ \]' })
$files = @()
foreach ($l in $taskLines) {
    foreach ($m in [regex]::Matches($l, '`([^`]+)`')) { $c = $m.Groups[1].Value; if ($c -match '[\\/]' -and $c -notmatch '\s') { $files += $c } }
    foreach ($m in [regex]::Matches($l, '(?<![`\w])((?:src|tests|db|docs|build|tools|res)/[\w./-]+)')) { $files += $m.Groups[1].Value }
}
$files = @($files | ForEach-Object { $_.TrimEnd('.', ',', ')') } | Select-Object -Unique)
$tags = @([regex]::Matches($slice, '\[test-impact:([a-z-]+)\]') | ForEach-Object { $_.Groups[1].Value } | Select-Object -Unique)
$scen = @(Get-WfScenarioIds $slice)
$reqs = @([regex]::Matches($slice, '\b(?:FR|NFR|SC)-\d+\b') | ForEach-Object { $_.Value } | Select-Object -Unique)

# ---- acceptance rows for those scenarios. A test without a scenario has a row keyed by its requirement id (FR-012).
$acc = New-Object System.Collections.Generic.List[string]
$rowReqs = @()
$accPath = Join-Path $fd 'acceptance-tests.md'
if (($scen.Count -or $reqs.Count) -and (Test-Path $accPath)) {
    $accText = [regex]::Replace((Get-Content $accPath -Raw -Encoding utf8), '(?ms)^## Index\b.*\z', '')
    foreach ($l in ($accText -split "`r?`n")) {
        if ($l -notmatch '^\|') { continue }
        if ($l -match '^\|\s*((?:FR|NFR|SC)-\d+)\s*\|') { if ($Matches[1] -in $reqs) { $rowReqs += $Matches[1]; $acc.Add($l) } }
        elseif (Get-WfScenarioIds $l | Where-Object { $_ -in $scen }) { $acc.Add($l) }
    }
}

# ---- Gherkin of those scenarios, with the Background of their story, and the text of the requirement rows
$gherkin = New-Object System.Collections.Generic.List[string]
$missing = @()
$specPath = Join-Path $fd 'spec.md'
$specText = if (Test-Path $specPath) { Get-Content $specPath -Raw -Encoding utf8 } else { '' }
if ($scen.Count) {
    $picked = @(Get-SpecScenarios $specText | Where-Object { $_.Id -in $scen })
    $missing = @($scen | Where-Object { $_ -notin $picked.Id })
    if ($picked.Count) {
        $gherkin.Add('```gherkin')
        foreach ($g in ($picked | Group-Object Block)) {
            if ($g.Group[0].Background) { $gherkin.Add("# $(($g.Group[0].Id -split '-')[0]): applies to each scenario up to the next Background"); $gherkin.Add($g.Group[0].Background); $gherkin.Add('') }
            foreach ($x in $g.Group) { $gherkin.Add($x.Text); $gherkin.Add('') }
        }
        $gherkin[$gherkin.Count - 1] = '```'
    }
}
foreach ($id in ($rowReqs | Select-Object -Unique)) {
    $m = [regex]::Match($specText, "(?m)^\s*[-*]\s+\*\*$([regex]::Escape($id))\*\*.*$")
    if ($m.Success) { $gherkin.Add(''); $gherkin.Add($m.Value.Trim()) } else { $missing += $id }
}

# ---- plan sections that mention the wave's files or types
$tokens = @()
foreach ($f in $files) { $tokens += [IO.Path]::GetFileNameWithoutExtension($f) }
foreach ($m in [regex]::Matches($slice, '`?\b([A-Z][A-Za-z0-9]{3,}(?:\.[A-Za-z_]\w+)?)\b`?')) { $tokens += ($m.Groups[1].Value -split '\.')[0] }
$tokens = @($tokens | Where-Object { $_.Length -ge 4 -and $_ -notmatch '^(Phase|Tests?|Write|Implement|Story|User|Run|Add|Test|Release|Debug|Setup|Polish)$' } | Select-Object -Unique)
$planOut = New-Object System.Collections.Generic.List[string]
$omitted = @()
$planPath = Join-Path $fd 'plan.md'
if ((Test-Path $planPath) -and $tokens.Count) {
    $used = 0
    foreach ($sec in (Get-MdSections (Get-Content $planPath -Raw -Encoding utf8))) {
        $hits = @($tokens | Where-Object { $sec.Body -match [regex]::Escape($_) }).Count
        if ($hits -eq 0) { continue }
        $body = if ($sec.Body.Length -gt $MaxSectionChars) { $sec.Body.Substring(0, $MaxSectionChars) + "`n... (cut; grep the heading in plan.md for the rest)" } else { $sec.Body }
        if ($used + $body.Length -gt $MaxPlanChars) { $omitted += $sec.Heading; continue }
        $planOut.Add($body); $planOut.Add(''); $used += $body.Length
    }
}

$graph = Get-WfFeatureGraph $fd
$rules = @($wf.rules | ForEach-Object { ".agent/rules/$_.md" })
$sb = [System.Text.StringBuilder]::new()
[void]$sb.AppendLine("# Wave brief: $($wf.ticket_key) - $Wave").AppendLine()
[void]$sb.AppendLine("Use this instead of reading spec.md, tasks.md, plan.md and acceptance-tests.md in full. Open a full artifact only for a heading this brief names as cut or omitted, and read just that line range.").AppendLine()
[void]$sb.AppendLine("tdd_mode: $($wf.tdd_mode) | WORKTREE: $($wf.worktree) | FEATURE_DIR: $fd")
[void]$sb.AppendLine("GRAPH: $(if ($graph) { $graph } else { 'none' })")
[void]$sb.AppendLine("owned_paths: $(@($wf.owned_paths) -join ', ')")
[void]$sb.AppendLine("test-impact tags in this wave: $(if ($tags) { $tags -join ', ' } else { 'none' }) (commands: .agent/workflow/verify-matrix.md rows for those tags)")
[void]$sb.AppendLine("layer rules (read only those your files fall under): $($rules -join ', ')").AppendLine()
[void]$sb.AppendLine("## Files ($($files.Count))")
foreach ($f in $files) { [void]$sb.AppendLine("- $f") }
[void]$sb.AppendLine().AppendLine("Task slice: $($open.Count) open of $($taskLines.Count)").AppendLine()
[void]$sb.AppendLine($slice).AppendLine()
if ($acc.Count) { [void]$sb.AppendLine("## Acceptance ($($scen -join ', '))").AppendLine(); foreach ($l in $acc) { [void]$sb.AppendLine($l) }; [void]$sb.AppendLine() }
if ($gherkin.Count) { [void]$sb.AppendLine('## Scenarios (from spec.md)').AppendLine(); foreach ($l in $gherkin) { [void]$sb.AppendLine($l) }; [void]$sb.AppendLine() }
if ($missing.Count) { [void]$sb.AppendLine("NOT IN SPEC: $($missing -join ', '). Ignore an id that belongs to another ticket. Otherwise do not guess the behaviour: return blocked: deviation for the task that needs it.").AppendLine() }
if ($planOut.Count) { [void]$sb.AppendLine('## Plan excerpt').AppendLine(); foreach ($l in $planOut) { [void]$sb.AppendLine($l) } }
if ($omitted.Count) { [void]$sb.AppendLine("Plan sections left out for size: $($omitted -join '; ')") }
[void]$sb.AppendLine().AppendLine('## Verify output rule').AppendLine('Run every build and test through `Invoke-Verify.ps1 -FeatureDir <fd> -Batch red|green -Name <wave>-red|green -Impact <tag> -Command ''...''`. Reason from its PASS/FAIL line and error lines only; never open or paste the full log.')

$dir = Join-Path $fd '.scratchpad/wave-briefs'
New-Item -ItemType Directory -Force -Path $dir | Out-Null
$name = ($Wave -replace '[^A-Za-z0-9]+', '-').Trim('-').ToLower()
$out = Join-Path $dir "$name.md"
[System.IO.File]::WriteAllText($out, $sb.ToString(), [System.Text.UTF8Encoding]::new($false))
[ordered]@{ brief = $out; bytes = (Get-Item $out).Length; tasks = $taskLines.Count; open = $open.Count; files = $files.Count; scenarios = $scen; not_in_spec = $missing } | ConvertTo-Json -Compress
