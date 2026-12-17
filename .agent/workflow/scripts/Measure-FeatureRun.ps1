<#
.SYNOPSIS
  Measures one finished (or running) feature run from its Claude Code transcripts and FEATURE_DIR, so that runs can be
  compared: token use, worker count, E&R and review passes, spec size, whole-file re-reads, graphify use, grilling.
  Sessions are found by their first message: a /wsa-feature call that names the issue number or the ticket key.
  Pass -Session for sessions that started another way. Writes FEATURE_DIR/reviews/run-metrics.json and prints it.
  Weighted tokens = input + 0.1 cache read + 1.25 cache write (5m) + 2 cache write (1h) + 5 output. A relative measure, not dollars.
.EXAMPLE
  ./Measure-FeatureRun.ps1 -FeatureDir specs/wsa-09-posting-dll
  ./Measure-FeatureRun.ps1 -FeatureDir specs/wsa-09-posting-dll -CompareTo specs/wsa-06-catalog-company-schema-v1
#>
[CmdletBinding()]
param(
    [string]$FeatureDir,
    [string[]]$Session = @(),
    [string]$CompareTo,
    [string]$TranscriptRoot
)
#Requires -Version 7.2
Import-Module (Join-Path $PSScriptRoot 'WorkflowLib.psm1') -Force
$ErrorActionPreference = 'Stop'

$fd = Resolve-WfFeatureDir $FeatureDir
$wf = Read-WfJson (Get-WorkflowPath $fd)
$state = Read-WfJson (Get-StatePath $fd)
if (-not $TranscriptRoot) { $TranscriptRoot = Join-Path $HOME ('.claude/projects/' + ((Get-MainRepoRoot -From $PSScriptRoot) -replace '[^A-Za-z0-9]', '-')) }
if (-not (Test-Path -LiteralPath $TranscriptRoot)) { throw "No transcripts at $TranscriptRoot; pass -TranscriptRoot." }

$Session = @($Session | ForEach-Object { $_ -split ',' } | ForEach-Object { $_.Trim() } | Where-Object { $_ })
$nn = [int]($wf.ticket_key -replace '\D', '')
$argRx = "(?i)(issues/|#)$($wf.issue_number)\b|\bwsa-?0*$nn\b"
$mains = @(foreach ($f in Get-ChildItem -LiteralPath $TranscriptRoot -Filter *.jsonl -File) {
        if ($Session.Count) { if ($Session | Where-Object { $f.BaseName.StartsWith($_) }) { $f }; continue }
        $first = Get-Content -LiteralPath $f.FullName -TotalCount 40 -Encoding utf8 | Where-Object { $_ -match '"type":"user"' } | Select-Object -First 1
        if ($first -match '<command-name>/wsa-feature</command-name>.*?<command-args>(.*?)</command-args>' -and $Matches[1] -match $argRx) { $f }
    })
if (-not $mains.Count) { throw "No /wsa-feature session for $($wf.ticket_key) (#$($wf.issue_number)) under $TranscriptRoot; pass -Session <id>." }

function Measure-Transcript([string]$Path) {
    $usage = @{}; $first = $null; $calls = @{}; $r = @{ weighted = 0.0; calls = 0; context = 0.0; start = 0; reads = @{}; graphify = 0; greps = 0 }
    foreach ($line in [System.IO.File]::ReadLines($Path)) {
        if ($line -notmatch '"type":"assistant"') { continue }
        try { $o = $line | ConvertFrom-Json -AsHashtable -Depth 64 } catch { continue }
        $m = $o['message']; if (-not $m -or -not $m['usage']) { continue }
        $usage[$m['id']] = $m['usage']   # one message spans several lines; the last one holds the final usage
        if (-not $first) { $first = $m['usage'] }
        foreach ($c in @($m['content'])) {
            if ($c -isnot [System.Collections.IDictionary] -or $c['type'] -ne 'tool_use' -or $calls.ContainsKey($c['id'])) { continue }
            $calls[$c['id']] = $true
            $in = $c['input']
            if ($c['name'] -eq 'Read') {
                $leaf = Split-Path -Leaf "$($in['file_path'])"
                if ($leaf -in 'spec.md', 'plan.md', 'tasks.md' -and -not $in['limit']) { $r.reads[$leaf] = 1 + [int]$r.reads[$leaf] }
            } elseif ($c['name'] -eq 'Grep') { $r.greps++ }
            elseif ($c['name'] -in 'Bash', 'PowerShell') {
                if ("$($in['command'])" -match '\bgraphify(\.exe)?["'']?\s+(query|path|explain)\b') { $r.graphify++ }
                elseif ("$($in['command'])" -match '^\s*(cd \S+\s*(&&|;)\s*)?(grep|rg)\b') { $r.greps++ }
            }
        }
    }
    $num = { param($u, $k) if ($u -and $u.Contains($k) -and $u[$k]) { [double]$u[$k] } else { 0.0 } }
    $ctx = { param($u) (& $num $u 'input_tokens') + (& $num $u 'cache_read_input_tokens') + (& $num $u 'cache_creation_input_tokens') }
    foreach ($u in $usage.Values) {
        $cc = if ($u.Contains('cache_creation')) { $u['cache_creation'] } else { $null }
        $w1 = & $num $cc 'ephemeral_1h_input_tokens'; $w5 = & $num $cc 'ephemeral_5m_input_tokens'
        if (-not ($w1 + $w5)) { $w5 = & $num $u 'cache_creation_input_tokens' }
        $r.weighted += (& $num $u 'input_tokens') + 0.1 * (& $num $u 'cache_read_input_tokens') + 1.25 * $w5 + 2 * $w1 + 5 * (& $num $u 'output_tokens')
        $r.context += & $ctx $u
        $r.calls++
    }
    $r.start = & $ctx $first
    return $r
}

$parent = @{ weighted = 0.0; calls = 0; context = 0.0 }
$agents = [ordered]@{}; $reads = [ordered]@{ 'spec.md' = 0; 'plan.md' = 0; 'tasks.md' = 0 }; $graphify = 0; $greps = 0; $subWeighted = 0.0; $subCount = 0
foreach ($f in $mains) {
    $p = Measure-Transcript $f.FullName
    foreach ($k in 'weighted', 'calls', 'context') { $parent[$k] += $p[$k] }
    $dir = Join-Path $TranscriptRoot "$($f.BaseName)/subagents"
    foreach ($s in @(Get-ChildItem -LiteralPath $dir -Filter 'agent-*.jsonl' -File -Recurse -ErrorAction SilentlyContinue)) {
        $metaPath = $s.FullName -replace '\.jsonl$', '.meta.json'
        $type = if (Test-Path -LiteralPath $metaPath) { "$((Read-WfJson $metaPath)['agentType'])" } else { 'unknown' }
        $a = Measure-Transcript $s.FullName
        if (-not $agents.Contains($type)) { $agents[$type] = [ordered]@{ count = 0; weighted_m = 0.0; start_context_k = 0.0 } }
        $agents[$type].count++; $agents[$type].weighted_m += $a.weighted / 1e6; $agents[$type].start_context_k += $a.start / 1e3
        foreach ($k in @($a.reads.Keys)) { $reads[$k] += $a.reads[$k] }
        $graphify += $a.graphify; $greps += $a.greps; $subWeighted += $a.weighted; $subCount++
    }
}
foreach ($v in $agents.Values) { $v.start_context_k = [Math]::Round($v.start_context_k / $v.count, 1); $v.weighted_m = [Math]::Round($v.weighted_m, 2) }

$kb = { param($n) $q = Join-Path $fd $n; if (Test-Path -LiteralPath $q) { [Math]::Round((Get-Item -LiteralPath $q).Length / 1KB, 1) } else { $null } }
$count = { param($pat) @(Get-ChildItem (Join-Path $fd 'reviews') -Filter $pat -File -ErrorAction SilentlyContinue).Count }
$passes = [ordered]@{}
foreach ($g in $state.gates.Keys) { if ($state.gates[$g].Contains('passes')) { $passes[$g] = $state.gates[$g].passes } }
$metrics = [ordered]@{
    ticket = $wf.ticket_key; risk_tier = $wf.risk_tier; grill = [bool]($wf.Contains('grill') -and $wf.grill); measured_at = Get-UtcStamp
    sessions = @($mains.BaseName)
    weighted_m = [Math]::Round(($parent.weighted + $subWeighted) / 1e6, 2)
    parent = [ordered]@{ weighted_m = [Math]::Round($parent.weighted / 1e6, 2); calls = $parent.calls; avg_context_k = $(if ($parent.calls) { [Math]::Round($parent.context / $parent.calls / 1e3) } else { 0 }) }
    subagents = $subCount; by_agent = $agents
    rework = [ordered]@{
        review_passes = $passes; er_verdicts_spec = & $count 'er-spec-*.md'; er_verdicts_plan = & $count 'er-plan-*.md'; er_verdicts_tasks = & $count 'er-tasks-*.md'
        er_verdicts_code = & $count 'er-code*-*.md'; waves = @($state.implement.completed_waves).Count
        convergence_phases = @(Get-WfWaves $fd | Where-Object { $_.title -match '^Convergence' }).Count
    }
    artifact_kb = [ordered]@{ spec = & $kb 'spec.md'; plan = & $kb 'plan.md'; tasks = & $kb 'tasks.md' }
    whole_file_reads = $reads
    graphify = [ordered]@{ queries = $graphify; greps = $greps }
}
New-Item -ItemType Directory -Force -Path (Join-Path $fd 'reviews') | Out-Null
Write-WfJson $metrics (Join-Path $fd 'reviews/run-metrics.json')
$metrics | Out-WfJson
if ($CompareTo) {
    $other = Join-Path (Resolve-WfFeatureDir $CompareTo) 'reviews/run-metrics.json'
    if (-not (Test-Path -LiteralPath $other)) { throw "Run Measure-FeatureRun.ps1 -FeatureDir $CompareTo first." }
    $b = Read-WfJson $other
    "`n| Metric | $($b.ticket) | $($metrics.ticket) |`n| --- | --- | --- |"
    foreach ($row in @(
            @('weighted tokens (M)', { $args[0].weighted_m }), @('parent (M)', { $args[0].parent.weighted_m }), @('parent average context (K)', { $args[0].parent.avg_context_k }),
            @('subagents', { $args[0].subagents }), @('spec (KB)', { $args[0].artifact_kb.spec }), @('spec E&R verdicts', { $args[0].rework.er_verdicts_spec }),
            @('spec review passes', { $args[0].rework.review_passes.spec_review }), @('convergence phases', { $args[0].rework.convergence_phases }),
            @('whole-file spec reads', { $args[0].whole_file_reads['spec.md'] }), @('graphify queries / greps', { "$($args[0].graphify.queries) / $($args[0].graphify.greps)" }), @('grilled', { $args[0].grill })
        )) { "| $($row[0]) | $(& $row[1] $b) | $(& $row[1] $metrics) |" }
}
