#Requires -Version 7.2
# Deterministic state engine for the wsa-feature workflow.
# Single writer for workflow.json, workflow-state.json, gates, history, revisions, context-pack.md.

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$script:RevisionArtifacts = @('spec.md', 'plan.md', 'tasks.md', 'test-profile.md', 'acceptance-tests.md', 'test-infra-proposal.md')
$script:StaleOnRevision = [ordered]@{
    'spec.md'             = @('spec_review', 'customer_review_spec', 'spec_signoff')
    'plan.md'             = @('architect_review', 'architecture_signoff')
    'tasks.md'            = @('start_implement')
    'acceptance-tests.md' = @('start_implement')
}
$script:GateArtifacts = [ordered]@{
    spec_review          = @('spec.md')
    customer_review_spec = @('spec.md')
    spec_signoff         = @('spec.md')
    architect_review     = @('plan.md')
    architecture_signoff = @('plan.md')
    start_implement      = @('tasks.md', 'acceptance-tests.md')
    customer_review_ux   = @('spec.md')
    ux_acceptance        = @('spec.md')
}
# Gates bound to the worktree HEAD commit instead of FEATURE_DIR artifacts.
$script:HeadBoundGates = @('tech_lead_review', 'merge_ready')
# Gates whose revision also includes workflow-state.json -> ux_run_id.
$script:UxBoundGates = @('customer_review_ux', 'ux_acceptance')
$script:PassingStatuses = @('GO', 'GO_WITH_GAPS', 'approved', 'approved_with_gaps', 'merge_ready', 'merge_ready_with_gaps', 'approve')
$script:NonStaleable = @($null, '', 'pending', 'skipped')
$script:ForbiddenCircuitKinds = @('script', 'human_gate')

# ---------------------------------------------------------------- paths / io
function Get-WfRoot { Split-Path -Parent $PSScriptRoot }

function Get-WfConfig { Read-WfJson (Join-Path (Get-WfRoot) 'config.json') }

function Get-MainRepoRoot {
    param([string]$From = (Get-Location).Path)
    $common = git -C $From rev-parse --path-format=absolute --git-common-dir 2>$null
    if (-not $common) { throw "Not inside a git repository: $From" }
    return (Split-Path -Parent ($common.Trim())) -replace '\\', '/'
}

function Read-WfJson {
    param([Parameter(Mandatory)][string]$Path)
    if (-not (Test-Path -LiteralPath $Path)) { throw "Missing JSON file: $Path" }
    $raw = Get-Content -LiteralPath $Path -Raw -Encoding utf8
    if ([string]::IsNullOrWhiteSpace($raw)) { return [ordered]@{} }
    return ($raw | ConvertFrom-Json -AsHashtable -Depth 64)
}

function Write-WfJson {
    param([Parameter(Mandatory)]$Object, [Parameter(Mandatory)][string]$Path)
    $dir = Split-Path -Parent $Path
    if ($dir -and -not (Test-Path -LiteralPath $dir)) { New-Item -ItemType Directory -Path $dir -Force | Out-Null }
    $json = ConvertTo-Json -InputObject $Object -Depth 64
    [System.IO.File]::WriteAllText($Path, ($json -replace "`r`n", "`n") + "`n", [System.Text.UTF8Encoding]::new($false))
}

function Get-WfSha256 {
    param([string]$Path)
    if (-not $Path -or -not (Test-Path -LiteralPath $Path)) { return $null }
    return (Get-FileHash -LiteralPath $Path -Algorithm SHA256).Hash.ToLowerInvariant()
}

# Artifact hash used for revision binding. tasks.md checkboxes are normalized so that ticking tasks off during
# implementation does not make start_implement stale; only real task edits do.
function Get-WfArtifactHash {
    param([string]$Path)
    if (-not $Path -or -not (Test-Path -LiteralPath $Path)) { return $null }
    if ((Split-Path -Leaf $Path) -ne 'tasks.md') { return Get-WfSha256 $Path }
    $text = (Get-Content -LiteralPath $Path -Raw -Encoding utf8) -replace '(?m)^(\s*[-*]\s*)\[[xX]\]', '$1[ ]' -replace "`r`n", "`n"
    $bytes = [System.Text.Encoding]::UTF8.GetBytes($text)
    return ([System.Convert]::ToHexString([System.Security.Cryptography.SHA256]::HashData($bytes))).ToLowerInvariant()
}

function Get-UtcStamp { (Get-Date).ToUniversalTime().ToString('yyyy-MM-ddTHH:mm:ssZ') }

function Get-StatePath([string]$FeatureDir) { Join-Path $FeatureDir 'workflow-state.json' }
function Get-WorkflowPath([string]$FeatureDir) { Join-Path $FeatureDir 'workflow.json' }

# ---------------------------------------------------------------- revisions / gates
function Sync-WfRevisions {
    param([Parameter(Mandatory)][string]$FeatureDir)
    $statePath = Get-StatePath $FeatureDir
    $state = Read-WfJson $statePath
    if (-not $state.Contains('revisions')) { $state['revisions'] = [ordered]@{} }
    $changed = @(); $stale = @()
    foreach ($name in $script:RevisionArtifacts) {
        $old = if ($state.revisions.Contains($name)) { $state.revisions[$name] } else { $null }
        $new = Get-WfArtifactHash (Join-Path $FeatureDir $name)
        $state.revisions[$name] = $new
        if ($null -ne $old -and $old -ne $new) {
            $changed += $name
            foreach ($gate in @($script:StaleOnRevision[$name])) {
                if (-not $gate) { continue }
                if ($state.gates.Contains($gate) -and ($script:NonStaleable -notcontains $state.gates[$gate].status)) {
                    $state.gates[$gate].status = 'stale'; $stale += $gate
                }
            }
        }
    }
    Write-WfJson $state $statePath
    return [ordered]@{ changed = $changed; stale_gates = @($stale | Select-Object -Unique); revisions = $state.revisions }
}

function Get-WfGateRevision {
    param([System.Collections.IDictionary]$State, [string]$FeatureDir, [string]$Gate)
    if ($script:HeadBoundGates -contains $Gate) { return Get-WfWorktreeHead $FeatureDir }
    if (-not $script:GateArtifacts.Contains($Gate)) { return $null }
    $parts = @(foreach ($a in $script:GateArtifacts[$Gate]) { Get-WfArtifactHash (Join-Path $FeatureDir $a) })
    if (@($parts | Where-Object { -not $_ }).Count -gt 0) { return $null }
    if ($script:UxBoundGates -contains $Gate) {
        if (-not ($State -and $State.Contains('ux_run_id') -and $State.ux_run_id)) { return $null }
        $parts += $State.ux_run_id
    }
    return ($parts -join ':')
}

function Get-WfWorktreeHead {
    param([string]$FeatureDir)
    $wfPath = Get-WorkflowPath $FeatureDir
    if (-not (Test-Path -LiteralPath $wfPath)) { return $null }
    $wt = (Read-WfJson $wfPath).worktree
    if (-not $wt -or -not (Test-Path -LiteralPath $wt)) { return $null }
    $head = git -C $wt rev-parse HEAD 2>$null
    if ($LASTEXITCODE -ne 0 -or -not $head) { return $null }
    return $head.Trim()
}

# Merge-base of the feature HEAD with origin/<base> (falls back to the local base branch). Diffs from this commit
# contain only this feature's changes, even after other features merge on GitHub.
function Get-WfBaseCommit {
    param([Parameter(Mandatory)]$Workflow)
    $wt = $Workflow.worktree; $base = $Workflow.base_branch
    foreach ($ref in "origin/$base", $base) {
        git -C $wt rev-parse --verify --quiet "$ref^{commit}" 2>$null | Out-Null
        if ($LASTEXITCODE -ne 0) { continue }
        $mb = git -C $wt merge-base HEAD $ref 2>$null
        if ($LASTEXITCODE -eq 0 -and $mb) { return $mb.Trim() }
    }
    throw "Cannot resolve the base commit: neither origin/$base nor $base shares history with HEAD in $wt"
}

function Set-WfGateStatus {
    param(
        [Parameter(Mandatory)][string]$FeatureDir, [Parameter(Mandatory)][string]$Gate,
        [Parameter(Mandatory)][string]$Status, [string]$BoundRevision, [string]$AgentsJson,
        [string[]]$HumanOwner, [string]$UxRunId
    )
    $statePath = Get-StatePath $FeatureDir
    $state = Read-WfJson $statePath
    $norm = $Status.Trim() -replace ' ', '_'
    if (-not $state.gates.Contains($Gate)) { $state.gates[$Gate] = [ordered]@{} }
    $g = $state.gates[$Gate]
    $g.status = $norm
    $g.at = Get-UtcStamp
    if ($UxRunId) { $g.ux_run_id = $UxRunId; $state['ux_run_id'] = $UxRunId }
    $rev = if ($BoundRevision) { $BoundRevision } else { Get-WfGateRevision $state $FeatureDir $Gate }
    if ($rev) { $g.bound_revision = $rev }
    if ($AgentsJson) { $g.agents = ($AgentsJson | ConvertFrom-Json -AsHashtable) }
    if ($HumanOwner) { $g.human_owner = @($HumanOwner) }
    Write-WfJson $state $statePath
    return $g
}

function Get-WfGateDispatchDecision {
    param([Parameter(Mandatory)][string]$FeatureDir, [Parameter(Mandatory)][string]$Gate)
    $state = Read-WfJson (Get-StatePath $FeatureDir)
    if (-not $state.gates.Contains($Gate)) { return [ordered]@{ action = 'dispatch'; reason = 'gate not recorded' } }
    $g = $state.gates[$Gate]
    if ($script:PassingStatuses -notcontains $g.status) { return [ordered]@{ action = 'dispatch'; reason = "status $($g.status)" } }
    $current = Get-WfGateRevision $state $FeatureDir $Gate
    if (-not $current) { return [ordered]@{ action = 'dispatch'; reason = 'no derivable revision (bind explicitly)' } }
    $bound = if ($g.Contains('bound_revision')) { $g.bound_revision } else { $null }
    if ($bound -and $bound -eq $current) { return [ordered]@{ action = 'skip'; reason = 'passed and bound revision unchanged' } }
    return [ordered]@{ action = 'dispatch'; reason = 'revision changed since gate passed' }
}

function Add-WfHistory {
    param(
        [Parameter(Mandatory)][string]$FeatureDir, [Parameter(Mandatory)][string]$Phase,
        [string]$Skill = 'parent', [string]$GateStatus, [string]$SetCurrentPhase, [string]$Status,
        [string]$Wave, [string]$Commit
    )
    $statePath = Get-StatePath $FeatureDir
    $state = Read-WfJson $statePath
    $row = [ordered]@{ phase = $Phase; completed_at = Get-UtcStamp; skill = $Skill }
    if ($GateStatus) { $row.gate_status = $GateStatus }
    if ($Wave) {
        $row.wave = $Wave
        if (-not $state.Contains('implement')) { $state.implement = [ordered]@{ completed_waves = @(); commits = @() } }
        $state.implement.completed_waves = @(@($state.implement.completed_waves) + $Wave | Select-Object -Unique)
        if ($Commit) { $row.commit = $Commit; $state.implement.commits = @(@($state.implement.commits) + [ordered]@{ wave = $Wave; sha = $Commit }) }
    }
    $state.history = @($state.history) + @($row)
    if ($SetCurrentPhase) { $state.current_phase = $SetCurrentPhase }
    if ($Status) { $state.status = $Status }
    Write-WfJson $state $statePath
    return $row
}

# ---------------------------------------------------------------- evaluate-and-refine progress
function Get-ErFindings([string]$Path) {
    $out = [ordered]@{ critical = @(); important = @(); minor = @() }
    if (-not (Test-Path -LiteralPath $Path)) { return $out }
    foreach ($line in Get-Content -LiteralPath $Path -Encoding utf8) {
        if ($line -match '^\s*\d+\.\s*\[(critical|important|minor)\]\s*(.+)$') { $out[$Matches[1]] += $Matches[2].Trim() }
    }
    return $out
}

function Test-WfErProgress {
    param([Parameter(Mandatory)][string]$FeatureDir, [Parameter(Mandatory)][string]$Artifact, [Parameter(Mandatory)][int]$Iteration)
    $reviews = Join-Path $FeatureDir 'reviews'
    $sidecar = Join-Path $reviews '.er-progress.json'
    $progress = if (Test-Path $sidecar) { Read-WfJson $sidecar } else { [ordered]@{} }
    $artifactPath = if ([System.IO.Path]::IsPathRooted($Artifact)) { $Artifact } else { Join-Path $FeatureDir $Artifact }
    $stem = [System.IO.Path]::GetFileNameWithoutExtension($artifactPath)
    $hash = Get-WfSha256 $artifactPath
    if (-not $progress.Contains($stem)) { $progress[$stem] = [ordered]@{} }
    $progress[$stem]["$Iteration"] = $hash
    Write-WfJson $progress $sidecar
    $cur = Get-ErFindings (Join-Path $reviews ('er-{0}-{1:D2}.md' -f $stem, $Iteration))
    $result = [ordered]@{ stalled = $false; minor_only_exit = $false; reason = ''; delta = ''; current_hash = $hash }
    if ($cur.critical.Count -eq 0 -and $cur.important.Count -eq 0) { $result.minor_only_exit = $true }
    if ($Iteration -le 1) { $result.reason = 'insufficient history'; return $result }
    $prev = Get-ErFindings (Join-Path $reviews ('er-{0}-{1:D2}.md' -f $stem, ($Iteration - 1)))
    $prevHash = $progress[$stem]["$($Iteration - 1)"]
    $result.delta = '{0:+0;-0;+0} critical / {1:+0;-0;+0} important / {2:+0;-0;+0} minor' -f ($cur.critical.Count - $prev.critical.Count), ($cur.important.Count - $prev.important.Count), ($cur.minor.Count - $prev.minor.Count)
    if ($prevHash -and $prevHash -eq $hash) { $result.stalled = $true; $result.reason = 'artifact unchanged since previous iteration' }
    elseif ($cur.critical.Count -gt 0 -and (($cur.critical -join "`n") -eq ($prev.critical -join "`n"))) { $result.stalled = $true; $result.reason = 'identical critical findings' }
    elseif ($cur.critical.Count -gt $prev.critical.Count) { $result.stalled = $true; $result.reason = 'critical findings increased' }
    else { $result.reason = if ($result.minor_only_exit) { 'minor only' } else { 'converging' } }
    return $result
}

# ---------------------------------------------------------------- ids / index / context pack
function Format-IdRanges {
    param([string[]]$Ids)
    if (-not $Ids) { return '' }
    $groups = $Ids | Select-Object -Unique | ForEach-Object {
        if ($_ -match '^([A-Z]+)-?(\d+)$') { [pscustomobject]@{ P = $Matches[1]; N = [int]$Matches[2]; Raw = $_ } }
    } | Group-Object P
    $parts = foreach ($g in ($groups | Sort-Object Name)) {
        $nums = $g.Group | Sort-Object N -Unique
        $fmt = { param($p, $n) if ($p -eq 'T') { 'T{0:D3}' -f $n } elseif ($p -in 'FR', 'SC', 'NFR') { '{0}-{1:D3}' -f $p, $n } else { '{0}-{1}' -f $p, $n } }
        $runs = @(); $start = $null; $prev = $null
        foreach ($x in $nums) {
            if ($null -eq $start) { $start = $x.N; $prev = $x.N; continue }
            if ($x.N -eq $prev + 1) { $prev = $x.N; continue }
            $runs += , @($start, $prev); $start = $x.N; $prev = $x.N
        }
        $runs += , @($start, $prev)
        ($runs | ForEach-Object { if ($_[0] -eq $_[1]) { & $fmt $g.Name $_[0] } else { '{0}..{1}' -f (& $fmt $g.Name $_[0]), (& $fmt $g.Name $_[1]) } }) -join ', '
    }
    # Gherkin scenario ids (US<n>-AC<m>) are listed as-is, ordered by story then criterion.
    $scenarios = @($Ids | Where-Object { $_ -match '^US\d+-AC\d+$' } | Select-Object -Unique |
        Sort-Object { [int]($_ -replace '^US(\d+)-AC\d+$', '$1') }, { [int]($_ -replace '^US\d+-AC(\d+)$', '$1') })
    if ($scenarios) { $parts = @($parts) + ($scenarios -join ', ') }
    return ($parts -join '; ')
}

function Get-WfIds([string]$Text) {
    $ids = @()
    foreach ($m in [regex]::Matches($Text, '\bUS(\d+)-AC(\d+)\b')) { $ids += "US$($m.Groups[1].Value)-AC$($m.Groups[2].Value)" }
    foreach ($m in [regex]::Matches($Text, '\b(AC|FR|NFR|SC|US|CO|MD|IN)-(\d{1,4})\b')) { $ids += "$($m.Groups[1].Value)-$($m.Groups[2].Value)" }
    foreach ($m in [regex]::Matches($Text, '\bT(\d{3,4})\b')) { $ids += "T$($m.Groups[1].Value)" }
    return $ids
}

function Write-WfArtifactIndex {
    param([Parameter(Mandatory)][string]$Path)
    $text = Get-Content -LiteralPath $Path -Raw -Encoding utf8
    $text = [regex]::Replace($text, '(?ms)^## Index\b.*?(?=^## |\z)', '').TrimEnd()
    $lines = $text -split "`r?`n"
    $entries = @(); $current = $null; $buffer = @()
    $flush = { if ($current) { $ids = Format-IdRanges (Get-WfIds ($buffer -join "`n")); $script:__e += $(if ($ids) { "$current ($ids)" } else { $current }) } }
    $script:__e = @()
    foreach ($l in $lines) {
        if ($l -match '^(##|###)\s+(.+?)\s*$') { & $flush; $current = ('  ' * ($Matches[1].Length - 2)) + '- ' + $Matches[2]; $buffer = @() }
        else { $buffer += $l }
    }
    & $flush
    $out = $text + "`n`n## Index (generated — regenerate with Update-ArtifactIndex.ps1; do not edit)`n`n" + ($script:__e -join "`n") + "`n"
    [System.IO.File]::WriteAllText($Path, $out, [System.Text.UTF8Encoding]::new($false))
    return $script:__e.Count
}

function Update-WfContextPack {
    param([Parameter(Mandatory)][string]$FeatureDir)
    $wf = Read-WfJson (Get-WorkflowPath $FeatureDir)
    $state = Read-WfJson (Get-StatePath $FeatureDir)
    $decPath = Join-Path $FeatureDir '.context-pack-decisions.json'
    $decisions = @(if (Test-Path $decPath) { Read-WfJson $decPath })
    $idText = ''
    foreach ($a in 'spec.md', 'plan.md', 'tasks.md', 'acceptance-tests.md') { $p = Join-Path $FeatureDir $a; if (Test-Path $p) { $idText += Get-Content $p -Raw } }
    $ids = Format-IdRanges (Get-WfIds $idText)
    $env = $wf.environment
    $sb = [System.Text.StringBuilder]::new()
    [void]$sb.AppendLine("# Context pack — $($wf.branch)").AppendLine()
    [void]$sb.AppendLine("ticket: $($wf.ticket_key) | issue: #$($wf.issue_number) | branch: $($wf.branch) | profile: $($wf.profile) | layers: $(@($wf.layers) -join ', ') | risk_tier: $($wf.risk_tier) | tdd_mode: $($wf.tdd_mode)")
    [void]$sb.AppendLine("ui_surface: $($wf.ui_surface) | primary_verification: $(@($wf.primary_verification) -join ', ') | base_branch: $($wf.base_branch)")
    [void]$sb.AppendLine("REPO_ROOT: $($wf.repo_root)")
    [void]$sb.AppendLine("WORKTREE: $($wf.worktree)")
    [void]$sb.AppendLine("FEATURE_DIR: $($wf.feature_dir)")
    $graph = Get-WfFeatureGraph $FeatureDir
    [void]$sb.AppendLine("GRAPH: $(if ($graph) { "$graph (graphify query/path/explain --graph <this>; rules/graphify.md)" } else { 'none (use grep; rules/graphify.md)' })")
    [void]$sb.AppendLine("owned_paths: $(@($wf.owned_paths) -join ', ')")
    [void]$sb.AppendLine("rules: $(@($wf.rules) -join ', ')")
    [void]$sb.AppendLine("env: " + (($env.Keys | ForEach-Object { "$_=$($env[$_])" }) -join '; '))
    [void]$sb.AppendLine().AppendLine('## Decisions')
    if ($decisions.Count) { $decisions | ForEach-Object { [void]$sb.AppendLine("- $_") } } else { [void]$sb.AppendLine('(none yet)') }
    [void]$sb.AppendLine().AppendLine('## Key IDs')
    [void]$sb.AppendLine($(if ($ids) { $ids } else { '(none extracted yet)' }))
    [void]$sb.AppendLine().AppendLine('## Artifacts')
    foreach ($a in $script:RevisionArtifacts) {
        $h = if ($state.revisions.Contains($a) -and $state.revisions[$a]) { $state.revisions[$a].Substring(0, 12) } else { '—' }
        [void]$sb.AppendLine("$a ($h)")
    }
    $path = Join-Path $FeatureDir 'context-pack.md'
    [System.IO.File]::WriteAllText($path, $sb.ToString(), [System.Text.UTF8Encoding]::new($false))
    return $path
}

function Add-WfContextPackDecision {
    param([Parameter(Mandatory)][string]$FeatureDir, [Parameter(Mandatory)][string]$Gate, [Parameter(Mandatory)][string]$Text)
    $decPath = Join-Path $FeatureDir '.context-pack-decisions.json'
    $list = @(if (Test-Path $decPath) { Read-WfJson $decPath })
    $list += "[$Gate] $Text"
    Write-WfJson $list $decPath
    return Update-WfContextPack $FeatureDir
}

# ---------------------------------------------------------------- pipeline steps / short circuits
function Get-WfStepEnabledDefault {
    param($Step, $Profile, [string]$RiskTier, $RiskTiers)
    $tier = $RiskTiers.risk_tiers[$RiskTier]
    if ($Step.kind -eq 'human_gate') {
        if ($Step.gate -eq 'ux_acceptance' -and -not $Profile.ui_surface) { return $false }
        $mode = $tier.human_gates[$Step.gate]
        return -not ($mode -eq $false -or $mode -eq 'off')
    }
    switch ($Step.id) {
        'discovery.strategic_analysis' { return $false }
        'intake.prepare_workspace' { return [bool](Get-WfGraphifyConfig).enabled }
        'release.ui_automation' { return [bool]$Profile.ui_surface }
        'release.customer_review_ux' { return ([bool]$Profile.ui_surface -and (Resolve-WfReviewPolicy $Profile $RiskTier 'release') -ne 'none') }
        'discovery.customer_review_spec' { return ((Resolve-WfReviewPolicy $Profile $RiskTier 'discovery') -ne 'none') }
    }
    if ($Step.Contains('evaluate_target') -and $Step.evaluate_target -ne 'analyze') {
        return [bool]$tier.refine_steps[$Step.evaluate_target]
    }
    return $true
}

function Resolve-WfReviewPolicy {
    param($Profile, [string]$RiskTier, [string]$Phase)
    $cr = $Profile.customer_review
    if (-not $cr) { return 'none' }
    if ($cr.Contains('by_risk_tier') -and $cr.by_risk_tier.Contains($RiskTier) -and $cr.by_risk_tier[$RiskTier].Contains($Phase)) { return $cr.by_risk_tier[$RiskTier][$Phase] }
    if ($cr.Contains($Phase)) { return $cr[$Phase] }
    return 'none'
}

function New-WfPipelineSteps {
    param($Profile, [string]$RiskTier, $RiskTiers)
    $catalog = Read-WfJson (Join-Path (Get-WfRoot) 'templates/pipeline-steps.json')
    $steps = foreach ($s in $catalog.steps) {
        $o = [ordered]@{}
        foreach ($k in $s.Keys) { $o[$k] = $s[$k] }
        $o.enabled = Get-WfStepEnabledDefault $s $Profile $RiskTier $RiskTiers
        $o
    }
    $analyze = $steps | Where-Object { $_.id -eq 'execution.analyze' }
    if ($analyze.enabled) { ($steps | Where-Object { $_.id -eq 'execution.analyze_fix' }).enabled = $true }
    return @($steps)
}

function Remove-WfDisabledFromCircuits {
    param($Steps, $Circuits)
    $enabled = @($Steps | Where-Object { $_.enabled } | ForEach-Object { $_.id })
    $out = foreach ($c in @($Circuits)) {
        $ids = @($c.step_ids | Where-Object { $enabled -contains $_ })
        if ($ids.Count -ge 2) { [ordered]@{ id = $c.id; step_ids = $ids } }
    }
    return @($out)
}

function Test-WfShortCircuits {
    param($Steps, $Circuits)
    $errors = @()
    $byId = @{}; foreach ($s in $Steps) { $byId[$s.id] = $s }
    $seenIds = @{}; $seenSteps = @{}
    foreach ($c in @($Circuits)) {
        $cid = $c.id
        if (-not $cid) { $errors += 'circuit without id'; continue }
        if ($seenIds.ContainsKey($cid)) { $errors += "${cid}: duplicate circuit id" }
        $seenIds[$cid] = $true
        $ids = @($c.step_ids)
        if ($ids.Count -lt 2) { $errors += "${cid}: needs at least 2 step_ids"; continue }
        $missing = @($ids | Where-Object { -not $byId.ContainsKey($_) })
        if ($missing) { $errors += "${cid}: unknown steps $($missing -join ',')"; continue }
        foreach ($i in $ids) {
            if ($seenSteps.ContainsKey($i)) { $errors += "${cid}: step $i already in circuit $($seenSteps[$i])" }
            $seenSteps[$i] = $cid
            if ($script:ForbiddenCircuitKinds -contains $byId[$i].kind) { $errors += "${cid}: step $i has forbidden kind $($byId[$i].kind)" }
        }
        $orders = @($ids | ForEach-Object { [int]$byId[$_].order })
        for ($k = 1; $k -lt $orders.Count; $k++) {
            if ($orders[$k] -le $orders[$k - 1]) { $errors += "${cid}: step_ids not in pipeline order"; break }
            $between = @($Steps | Where-Object { [int]$_.order -gt $orders[$k - 1] -and [int]$_.order -lt $orders[$k] -and $_.enabled })
            if ($between) { $errors += "${cid}: enabled step(s) $(($between | ForEach-Object id) -join ',') between $($ids[$k-1]) and $($ids[$k])" }
        }
        if (-not @($ids | Where-Object { $byId[$_].enabled })) { $errors += "${cid}: no enabled steps in circuit" }
    }
    return @($errors)
}

function Get-WfExecutionUnits {
    param($Steps, $Circuits)
    $stepToCircuit = @{}
    foreach ($c in @($Circuits)) { foreach ($i in $c.step_ids) { $stepToCircuit[$i] = $c } }
    $units = @(); $emitted = @{}
    foreach ($s in ($Steps | Sort-Object { [int]$_.order })) {
        if (-not $s.enabled) { continue }
        if ($stepToCircuit.ContainsKey($s.id)) {
            $c = $stepToCircuit[$s.id]
            if ($emitted.ContainsKey($c.id)) { continue }
            $members = @($c.step_ids | Where-Object { $sid = $_; ($Steps | Where-Object { $_.id -eq $sid }).enabled })
            if ($members.Count -ge 2) { $units += [ordered]@{ type = 'short_circuit'; id = $c.id; step_ids = $members }; $emitted[$c.id] = $true; continue }
        }
        $u = [ordered]@{ type = 'single'; step_id = $s.id; kind = $s.kind; skill = $s.skill }
        $units += $u
    }
    return @($units)
}

# ---------------------------------------------------------------- profiles
function Get-OwnedPrefix([string]$Glob) {
    $g = ($Glob -replace '\\', '/').TrimStart('/')
    $idx = $g.IndexOfAny([char[]]'*?[')
    if ($idx -ge 0) { $g = $g.Substring(0, $idx) }
    return $g
}

function Resolve-WfProfile {
    param([Parameter(Mandatory)][string[]]$OwnedPaths, [string]$RiskTier)
    $root = Join-Path (Get-WfRoot) 'profiles'
    $manifest = Read-WfJson (Join-Path $root 'manifest.json')
    $riskTiers = Read-WfJson (Join-Path $root '_shared/risk-tiers.json')
    $profiles = [ordered]@{}
    foreach ($id in $manifest.profiles) { $profiles[$id] = Read-WfJson (Join-Path $root "$id.json") }
    # Paths under tests/ are neutral: a ticket that owns its own tests keeps the layer of its production code.
    # They decide the profile only when the ticket owns nothing but tests.
    # "**/name" globs have an empty prefix and say nothing about the layer.
    $prefixes = @($OwnedPaths | ForEach-Object { Get-OwnedPrefix $_ } | Where-Object { $_ -and $_ -notmatch '^docs/(evidence|traceability)/' })
    $prodPrefixes = @($prefixes | Where-Object { $_ -notmatch '^tests/' })
    $scored = if ($prodPrefixes.Count) { $prodPrefixes } else { $prefixes }
    $scores = [ordered]@{}; $unmatched = @()
    foreach ($prefix in $scored) {
        $hit = $false
        foreach ($id in $profiles.Keys) {
            foreach ($pp in @($profiles[$id].path_prefixes)) {
                if ($prefix.StartsWith($pp, [StringComparison]::OrdinalIgnoreCase) -or ($prefix -and $pp.StartsWith($prefix, [StringComparison]::OrdinalIgnoreCase))) {
                    $scores[$id] = 1 + $(if ($scores.Contains($id)) { $scores[$id] } else { 0 }); $hit = $true; break
                }
            }
        }
        if (-not $hit) { $unmatched += $prefix }
    }
    # Exception: owned UI test projects (acceptance) still count when no production layer has a UI surface,
    # e.g. a build-infra ticket that owns the end-to-end suite keeps ui-automation / acceptance-full verification.
    if ($prodPrefixes.Count -and -not @($scores.Keys | Where-Object { $profiles[$_].ui_surface }).Count) {
        foreach ($prefix in @($prefixes | Where-Object { $_ -match '^tests/' })) {
            foreach ($id in $profiles.Keys) {
                if (-not $profiles[$id].ui_surface) { continue }
                foreach ($pp in @($profiles[$id].path_prefixes)) {
                    if ($prefix.StartsWith($pp, [StringComparison]::OrdinalIgnoreCase) -or $pp.StartsWith($prefix, [StringComparison]::OrdinalIgnoreCase)) {
                        $scores[$id] = 1 + $(if ($scores.Contains($id)) { $scores[$id] } else { 0 }); break
                    }
                }
            }
        }
    }
    $matched = @($scores.Keys)
    if ($matched.Count -gt 1 -and $matched -contains 'docs') { $matched = @($matched | Where-Object { $_ -ne 'docs' }) }
    if ($matched.Count -eq 0) { $matched = @('docs') }
    $tierOrder = @('low', 'medium', 'high')
    if ($matched.Count -eq 1) {
        $id = $matched[0]; $prof = $profiles[$id]
    } else {
        $id = 'cross-stack'; $prof = Read-WfJson (Join-Path $root 'cross-stack.json')
        $layerProfiles = $matched | ForEach-Object { $profiles[$_] }
        $prof.ui_surface = [bool](@($layerProfiles | Where-Object { $_.ui_surface }).Count)
        $prof.primary_verification = @($layerProfiles | ForEach-Object { $_.primary_verification } | Select-Object -Unique)
        $prof.rules = @($prof.rules + ($layerProfiles | ForEach-Object { $_.rules }) | Select-Object -Unique)
        $prof.test_projects = @($layerProfiles | ForEach-Object { $_.test_projects } | Select-Object -Unique)
        $prof.default_risk_tier = ($layerProfiles | ForEach-Object { $_.default_risk_tier } | Sort-Object { $tierOrder.IndexOf($_) } | Select-Object -Last 1)
    }
    $tier = if ($RiskTier) { $RiskTier } elseif ($prof.default_risk_tier) { $prof.default_risk_tier } else { 'medium' }
    return [ordered]@{
        profile_id = $id; layers = $matched; unmatched = @($unmatched); profile = $prof; risk_tier = $tier
        human_gates = $riskTiers.risk_tiers[$tier].human_gates; risk_tiers = $riskTiers
    }
}

# ---------------------------------------------------------------- owned paths
function ConvertTo-WfGlobRegex([string]$Glob) {
    $g = ($Glob -replace '\\', '/').TrimStart('/')
    if ($g.EndsWith('/')) { $g += '**' }
    $rx = [regex]::Escape($g)
    $rx = $rx -replace '\\\*\\\*/', '(?:.*/)?' -replace '\\\*\\\*', '.*' -replace '\\\*', '[^/]*' -replace '\\\?', '[^/]'
    return "^$rx$"
}

function Get-WfOwnedPatterns {
    param($Workflow)
    $globs = @($Workflow.owned_paths)
    $key = $Workflow.ticket_key
    $globs += "docs/evidence/$key/**", "docs/traceability/$key.md"
    $extra = foreach ($g in $globs) { if ($g -match '\.(cpp|c)$') { $g -replace '\.(cpp|c)$', '.h' } }
    return @($globs + $extra | Select-Object -Unique)
}

function Test-WfOwnedPaths {
    param([Parameter(Mandatory)][string]$FeatureDir)
    $wf = Read-WfJson (Get-WorkflowPath $FeatureDir)
    $wt = $wf.worktree
    $baseCommit = Get-WfBaseCommit $wf
    $files = @()
    foreach ($gitArgs in @(@('diff', '--name-only', $baseCommit, 'HEAD'), @('diff', '--name-only', 'HEAD'), @('ls-files', '--others', '--exclude-standard'))) {
        $out = git -C $wt @gitArgs
        if ($LASTEXITCODE -ne 0) { throw "git $($gitArgs -join ' ') failed in $wt" }
        $files += $out
    }
    $files = @($files | Where-Object { $_ } | ForEach-Object { $_ -replace '\\', '/' } | Select-Object -Unique)
    $patterns = Get-WfOwnedPatterns $wf | ForEach-Object { ConvertTo-WfGlobRegex $_ }
    $violations = @($files | Where-Object { $f = $_; -not ($patterns | Where-Object { $f -match $_ }) })
    return [ordered]@{ ok = ($violations.Count -eq 0); base_commit = $baseCommit; checked = $files.Count; violations = $violations; patterns = @(Get-WfOwnedPatterns $wf) }
}

# ---------------------------------------------------------------- issue parsing
function Get-WfIssueInfo {
    param([Parameter(Mandatory)][string]$Issue, [string]$Repo)
    $num = $Issue.TrimStart('#')
    $ghArgs = @('issue', 'view', $num, '--json', 'number,title,body,state,labels,url')
    if ($Repo) { $ghArgs += @('--repo', $Repo) }
    if ($num -match '^(?i)wsa-?(\d+)$') {
        $key = 'WSA-{0:D2}' -f [int]$Matches[1]
        $search = @('issue', 'list', '--state', 'all', '--search', "`"[$key]`" in:title", '--json', 'number,title', '--limit', '5')
        if ($Repo) { $search += @('--repo', $Repo) }
        $hit = (gh @search | ConvertFrom-Json) | Where-Object { $_.title.StartsWith("[$key]") } | Select-Object -First 1
        if (-not $hit) { throw "No issue titled [$key]" }
        $ghArgs[2] = "$($hit.number)"
    }
    $info = gh @ghArgs | ConvertFrom-Json -AsHashtable
    if ($info.title -notmatch '^\[(WSA-\d+)\]\s*(.+)$') { throw "Issue #$($info.number) title has no [WSA-nn] key" }
    $info.ticket_key = $Matches[1]; $info.ticket_title = $Matches[2]
    $info.owned_paths = @(Get-WfOwnedPathsFromBody $info.body)
    $info.depends_on = @(Get-WfDependsFromBody $info.body)
    return $info
}

function Get-WfOwnedPathsFromBody([string]$Body) {
    $paths = @()
    foreach ($line in ($Body -split "`r?`n")) {
        if ($line -match '^\s*-\s*\*\*Owns[^*]*\*\*') {
            # Parenthesized asides ("(except `X.*` ...)", "(app, `CmdShell.cpp`, ...)") qualify a path; they do not grant ownership.
            $seg = $line -replace '\([^)]*\)', ''
            foreach ($m in [regex]::Matches($seg, '`([^`]+)`')) {
                $p = $m.Groups[1].Value.Trim() -replace '\\', '/'
                if ($p -notmatch '^[\w./*\-]+$' -or $p -notmatch '[/.]') { continue }
                $rooted = $p.StartsWith('/')
                $p = $p.TrimStart('/')
                # A bare name (`CmdCompany.cpp`, `*.vcxproj`, `Workshop.sln`) may live anywhere in the repo.
                if (-not $rooted -and $p -notmatch '/') { $p = "**/$p" }
                $paths += $p
            }
        }
    }
    return @($paths | Select-Object -Unique)
}

function Get-WfDependsFromBody([string]$Body) {
    $line = ($Body -split "`r?`n") | Where-Object { $_ -match '\*\*Depends on:\*\*' } | Select-Object -First 1
    if (-not $line) { return @() }
    $seg = ($line -split '\*\*Blocks:\*\*')[0]
    return @([regex]::Matches($seg, '#(\d+)') | ForEach-Object { [int]$_.Groups[1].Value } | Select-Object -Unique)
}

function ConvertTo-WfSlug([string]$Text, [int]$Words = 4) {
    $w = ($Text.ToLowerInvariant() -replace '[^a-z0-9]+', ' ').Trim() -split '\s+' | Where-Object { $_ -notin 'and', 'the', 'a', 'an', 'of', 'for', 'to', 'with', 'by', 'in', 'on' }
    return (($w | Select-Object -First $Words) -join '-')
}

function Out-WfJson { param([Parameter(ValueFromPipeline)]$InputObject) process { $InputObject | ConvertTo-Json -Depth 32 } }

# ---------------------------------------------------------------- graphify (knowledge graph of src/)
function Get-WfGraphifyConfig {
    $cfg = Get-WfConfig
    $g = if ($cfg.Contains('graphify')) { $cfg.graphify } else { @{} }
    return [ordered]@{
        enabled = if ($g.Contains('enabled')) { [bool]$g.enabled } else { $false }
        scopes  = @(if ($g.Contains('scopes') -and $g.scopes) { $g.scopes } else { 'src' })
        out_dir = if ($g.Contains('out_dir') -and $g.out_dir) { $g.out_dir } else { 'graphify-out' }
    }
}

function Get-WfGraphifyExe {
    if ($env:WSA_GRAPHIFY_EXE) { return $env:WSA_GRAPHIFY_EXE }
    $c = Get-Command graphify -CommandType Application -ErrorAction SilentlyContinue | Select-Object -First 1
    if ($c) { return $c.Source }
    return $null
}

# Runs graphify with the scope folder as the working directory, so graphify-out/ is written inside the scope.
function Invoke-WfGraphify {
    param([Parameter(Mandatory)][string]$ScopeRoot, [Parameter(Mandatory)][string[]]$Arguments)
    $exe = Get-WfGraphifyExe
    if (-not $exe) { return [ordered]@{ ok = $false; status = 'graphify_not_on_path'; exit_code = $null; output = '' } }
    Push-Location -LiteralPath $ScopeRoot
    try {
        $global:LASTEXITCODE = 0
        $out = & $exe @Arguments 2>&1 | Out-String
        $code = $LASTEXITCODE
    } catch {
        $out = $_.Exception.Message; $code = 1
    } finally { Pop-Location }
    $tail = (($out -split "`r?`n") | Where-Object { $_ } | Select-Object -Last 5) -join "`n"
    return [ordered]@{ ok = ($code -eq 0); status = $(if ($code -eq 0) { 'ok' } else { 'failed' }); exit_code = $code; output = $tail }
}

# Incremental update (graph exists) or first offline AST build (-Build) for each scope under RepoRoot.
function Update-WfGraph {
    param([Parameter(Mandatory)][string]$RepoRoot, [string[]]$Scopes, [switch]$Build)
    $gc = Get-WfGraphifyConfig
    if (-not $Scopes) { $Scopes = $gc.scopes }
    foreach ($scope in $Scopes) {
        $root = Join-Path $RepoRoot $scope
        $graph = Join-Path $root "$($gc.out_dir)/graph.json"
        $r = [ordered]@{ scope = $scope; scope_root = ($root -replace '\\', '/'); graph = ($graph -replace '\\', '/'); action = $null; status = $null; reason = $null; exit_code = $null; output = $null }
        if (-not (Test-Path -LiteralPath $root)) { $r.status = 'skipped'; $r.reason = 'scope folder missing'; $r; continue }
        if (Test-Path -LiteralPath $graph) { $r.action = 'update'; $graphifyArgs = @('update', '.') }
        elseif ($Build) { $r.action = 'build'; $graphifyArgs = @('extract', '.', '--code-only') }
        else { $r.status = 'skipped'; $r.reason = 'no graph yet: build it on the main checkout with Update-FeatureGraph.ps1 -Build'; $r; continue }
        $run = Invoke-WfGraphify -ScopeRoot $root -Arguments $graphifyArgs
        $r.exit_code = $run.exit_code; $r.output = $run.output
        $r.status = switch ($run.status) {
            'graphify_not_on_path' { 'graphify_not_on_path' }
            'failed' { "$($r.action)_failed" }
            default { if (Test-Path -LiteralPath $graph) { if ($r.action -eq 'build') { 'built' } else { 'updated' } } else { "$($r.action)_failed" } }
        }
        if ($r.status -like '*_failed' -and $run.ok) { $r.reason = 'graphify exited 0 but wrote no graph.json' }
        $r
    }
}

function Get-WfGraphScopesPath([string]$FeatureDir) { Join-Path $FeatureDir 'graphify-scopes.json' }

# $true / $false when Repo is a git work tree, $null when it is not one (nothing to protect).
function Test-WfPathIgnored {
    param([Parameter(Mandatory)][string]$Repo, [Parameter(Mandatory)][string]$Path)
    if (-not (Test-Path -LiteralPath $Repo)) { return $null }
    $inside = git -C $Repo rev-parse --is-inside-work-tree 2>$null
    if ($LASTEXITCODE -ne 0 -or "$inside".Trim() -ne 'true') { return $null }
    git -C $Repo check-ignore -q --no-index -- $Path 2>$null
    return ($LASTEXITCODE -eq 0)
}

# Seeds the worktree's <scope>/graphify-out from the main checkout (copy only; -Update also runs graphify update).
function Initialize-WfFeatureGraph {
    param([Parameter(Mandatory)][string]$FeatureDir, [switch]$Update, [switch]$Force, [switch]$WhatIf)
    $wf = Read-WfJson (Get-WorkflowPath $FeatureDir)
    $gc = Get-WfGraphifyConfig
    $results = foreach ($scope in $gc.scopes) {
        $src = Join-Path $wf.repo_root "$scope/$($gc.out_dir)"
        $dstRoot = Join-Path $wf.worktree $scope
        $dst = Join-Path $dstRoot $gc.out_dir
        $r = [ordered]@{
            scope = $scope; main_graph = ((Join-Path $src 'graph.json') -replace '\\', '/')
            worktree_scope = ($dstRoot -replace '\\', '/'); worktree_graph = ((Join-Path $dst 'graph.json') -replace '\\', '/')
            status = $null; reason = $null; update = 'skipped'
        }
        if (-not $gc.enabled) { $r.status = 'disabled'; $r.reason = 'config.json graphify.enabled is false' }
        elseif (-not (Test-Path -LiteralPath (Join-Path $src 'graph.json'))) { $r.status = 'skipped'; $r.reason = 'no graph on the main checkout' }
        elseif (-not (Test-Path -LiteralPath $dstRoot)) { $r.status = 'skipped'; $r.reason = 'scope folder missing in the worktree' }
        elseif ((Test-WfPathIgnored -Repo $wf.worktree -Path "$scope/$($gc.out_dir)/graph.json") -eq $false) {
            # An unignored graph would show up as untracked files outside owned_paths and block every commit.
            $r.status = 'skipped'; $r.reason = "$scope/$($gc.out_dir)/ is not gitignored in the worktree: the base branch needs the graphify-out/ line in .gitignore"
        }
        elseif ((Test-Path -LiteralPath (Join-Path $dst 'graph.json')) -and -not $Force) { $r.status = 'present'; $r.reason = 'worktree graph kept; pass -Force to copy again' }
        elseif ($WhatIf) { $r.status = 'whatif' }
        else {
            if (Test-Path -LiteralPath $dst) { Remove-Item -LiteralPath $dst -Recurse -Force }
            Copy-Item -LiteralPath $src -Destination $dstRoot -Recurse -Force
            $r.status = 'seeded'
        }
        if ($Update -and -not $WhatIf -and $r.status -in 'seeded', 'present') {
            $r.update = (Update-WfGraph -RepoRoot $wf.worktree -Scopes $scope).status
        }
        $r
    }
    $results = @($results)
    $usable = @($results | Where-Object { $_.status -in 'seeded', 'present' })
    $overall = if ($usable.Count -eq $results.Count -and $results.Count) { 'ready' } elseif ($usable.Count) { 'partial' } else { 'skipped' }
    $doc = [ordered]@{
        prepared_at = Get-UtcStamp; repo_root = $wf.repo_root; worktree = $wf.worktree; branch = $wf.branch
        status = $overall; graph = $(if ($usable.Count) { $usable[0].worktree_graph } else { $null }); scopes = $results
    }
    if (-not $WhatIf) { Write-WfJson $doc (Get-WfGraphScopesPath $FeatureDir) }
    $doc.path = (Get-WfGraphScopesPath $FeatureDir) -replace '\\', '/'
    return $doc
}

# The graph agents query for this feature: the seeded worktree graph, else nothing (agents fall back to grep).
function Get-WfFeatureGraph {
    param([Parameter(Mandatory)][string]$FeatureDir)
    $p = Get-WfGraphScopesPath $FeatureDir
    if (-not (Test-Path -LiteralPath $p)) { return $null }
    $doc = Read-WfJson $p
    foreach ($s in @($doc.scopes)) { if ($s.status -in 'seeded', 'present' -and (Test-Path -LiteralPath $s.worktree_graph)) { return $s.worktree_graph } }
    return $null
}

function Resolve-WfFeatureDir {
    param([string]$FeatureDir)
    if ($FeatureDir) { return (Resolve-Path -LiteralPath $FeatureDir).Path -replace '\\', '/' }
    if ($env:WSA_FEATURE_DIR) { return $env:WSA_FEATURE_DIR -replace '\\', '/' }
    $branch = (git rev-parse --abbrev-ref HEAD 2>$null)
    if ($branch -and $branch -match '^wsa-\d{2}-') {
        $cfg = Get-WfConfig
        $candidate = Join-Path (Get-MainRepoRoot) (Join-Path $cfg.feature_dir_root $branch.Trim())
        if (Test-Path $candidate) { return $candidate -replace '\\', '/' }
    }
    throw 'Cannot resolve FEATURE_DIR: pass -FeatureDir, set WSA_FEATURE_DIR, or run inside a wsa-<nn>-<slug> worktree that has been through intake.'
}

Export-ModuleMember -Function * -Variable RevisionArtifacts, StaleOnRevision, GateArtifacts, PassingStatuses
