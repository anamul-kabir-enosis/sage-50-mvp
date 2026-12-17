#Requires -Version 7.2
# Run: Invoke-Pester .agent/workflow/scripts/tests
# Review caps, gate batches, waves, verify digest, Complete-Unit, Invoke-Verify and the push checks.
BeforeAll {
    Import-Module (Join-Path $PSScriptRoot '../WorkflowLib.psm1') -Force
    $script:Scripts = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
    $script:Wf = (Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
    $script:Tiers = Read-WfJson (Join-Path $Wf 'profiles/_shared/risk-tiers.json')
    $script:Circuits = (Read-WfJson (Join-Path $Wf 'profiles/_shared/default-short-circuits.json')).pipeline_short_circuits

    # A git repository with one commit on a ticket branch, and a feature folder for it.
    function New-Feature([string]$Tier = 'medium', [string]$ProfileId = 'managed-data', [switch]$Grill) {
        $root = Join-Path ([System.IO.Path]::GetTempPath()) ("wsa-pipe-" + [guid]::NewGuid().ToString('N').Substring(0, 8))
        $repo = Join-Path $root 'repo'; $fd = Join-Path $root 'repo/specs/wsa-98-sample'
        New-Item -ItemType Directory -Path (Join-Path $fd 'reviews') -Force | Out-Null
        git init -q -b wsa-98-sample $repo
        git -C $repo config user.email t@example.invalid; git -C $repo config user.name t
        Set-Content (Join-Path $repo '.gitignore') 'specs/'
        Set-Content (Join-Path $repo 'a.txt') '1'; git -C $repo add .; git -C $repo commit -q -m init
        $p = Read-WfJson (Join-Path $Wf "profiles/$ProfileId.json")
        $steps = New-WfPipelineSteps -Profile $p -RiskTier $Tier -RiskTiers $Tiers -Grill:$Grill
        $t = $Tiers.risk_tiers[$Tier]
        Write-WfJson ([ordered]@{
                ticket_key = 'WSA-98'; issue_number = 98; title = 'Sample'; branch = 'wsa-98-sample'; base_branch = 'developemnt'
                repo_root = ($repo -replace '\\', '/'); worktree = ($repo -replace '\\', '/'); feature_dir = ($fd -replace '\\', '/')
                owned_paths = @('src/**'); profile = $ProfileId; layers = @($ProfileId); risk_tier = $Tier; tdd_mode = 'wave'; ui_surface = [bool]$p.ui_surface
                primary_verification = @('unit-managed'); rules = @(); human_gates = $t.human_gates; environment = [ordered]@{}
                gate_batches = $t.gate_batches; review_passes = $t.review_passes
                evaluate_and_refine = [ordered]@{ max_iterations = $t.er_max_iterations }
                pipeline_steps = $steps; pipeline_short_circuits = @(Remove-WfDisabledFromCircuits -Steps $steps -Circuits $Circuits)
            }) (Join-Path $fd 'workflow.json')
        Copy-Item (Join-Path $Wf 'templates/workflow-state.initial.json') (Join-Path $fd 'workflow-state.json')
        return [pscustomobject]@{ Root = $root; Repo = $repo; Fd = $fd }
    }
    function Get-State($F) { Read-WfJson (Join-Path $F.Fd 'workflow-state.json') }
    function Complete-Unit($F, [hashtable]$A) { & (Join-Path $Scripts 'Complete-Unit.ps1') -FeatureDir $F.Fd @A | ConvertFrom-Json }
    function Get-Units($F, [string]$From) {
        $a = @{ FeatureDir = $F.Fd }; if ($From) { $a.From = $From }
        return @(& (Join-Path $Scripts 'Get-ExecutionUnits.ps1') @a | ConvertFrom-Json)
    }
    function Invoke-Verify($F, [string[]]$A) {
        $o = & (Get-Process -Id $PID).Path -NoProfile -File (Join-Path $Scripts 'Invoke-Verify.ps1') -FeatureDir $F.Fd @A 2>&1 | Out-String
        return [pscustomobject]@{ Code = $LASTEXITCODE; Text = $o }
    }
    function Add-Commit($F, [string]$Path, [string]$Text) {
        $full = Join-Path $F.Repo $Path
        New-Item -ItemType Directory -Force (Split-Path $full) | Out-Null
        Set-Content $full $Text; git -C $F.Repo add -- $Path; git -C $F.Repo commit -q -m "WSA-98 - $Text"
        return (git -C $F.Repo rev-parse HEAD).Trim()
    }
}

Describe 'Catalog' {
    It 'has one phase entry with an existing doc and a known agent for every agent step' {
        $steps = (Read-WfJson (Join-Path $Wf 'templates/pipeline-steps.json')).steps
        $cat = Read-WfJson (Join-Path $Wf 'phases.json')
        @($steps | Where-Object kind -eq 'agent').Count | Should -BeGreaterThan 10
        foreach ($s in $steps | Where-Object kind -eq 'agent') {
            $p = $cat.phases[$s.id]
            $p | Should -Not -BeNullOrEmpty -Because $s.id
            Test-Path (Join-Path $Wf $p.doc) | Should -BeTrue -Because $p.doc
            $agent = if ($p.Contains('agent')) { $p.agent } else { $cat.default_agent }
            Test-Path (Join-Path $Wf "../agents/$agent.md") | Should -BeTrue -Because $agent
        }
    }
    It 'runs the final verify after converge' {
        $steps = (Read-WfJson (Join-Path $Wf 'templates/pipeline-steps.json')).steps
        ($steps | Where-Object id -eq 'implement.verify').order | Should -BeGreaterThan ($steps | Where-Object id -eq 'implement.converge').order
    }
    It 'keeps tech-lead review and final verify on at every tier' {
        foreach ($t in 'low', 'medium', 'high') {
            $s = New-WfPipelineSteps -Profile (Read-WfJson (Join-Path $Wf 'profiles/managed-data.json')) -RiskTier $t -RiskTiers $Tiers
            ($s | Where-Object id -eq 'release.tech_lead_review').enabled | Should -BeTrue
            ($s | Where-Object id -eq 'implement.verify').enabled | Should -BeTrue
        }
    }
    It 'has no dead relative links in the workflow docs' {
        $bad = foreach ($f in Get-ChildItem $Wf, (Join-Path $Wf '../agents'), (Join-Path $Wf '../commands') -Recurse -Filter *.md | Where-Object { $_.FullName -notmatch '[\\/]templates[\\/]' }) {
            foreach ($m in [regex]::Matches((Get-Content $f -Raw), '\]\(([^)#\s]+)(?:#[^)]*)?\)')) {
                $l = $m.Groups[1].Value
                if ($l -match '^(https?:|mailto:|<)' -or $l -match '[\[\]<>]') { continue }
                if (-not (Test-Path (Join-Path $f.DirectoryName $l))) { "$($f.Name): $l" }
            }
        }
        $bad | Should -BeNullOrEmpty
    }
}

Describe 'Review pass caps' {
    BeforeEach { $f = New-Feature; Set-Content (Join-Path $f.Fd 'spec.md') 'v1' }
    AfterEach { Remove-Item $f.Root -Recurse -Force }

    It 'carries a passed review whose artifact changed once the cap is used' {
        [void](Sync-WfRevisions -FeatureDir $f.Fd)
        [void](Set-WfGateStatus -FeatureDir $f.Fd -Gate spec_review -Status GO)
        Set-Content (Join-Path $f.Fd 'spec.md') 'v2'
        (Get-WfGateDispatchDecision -FeatureDir $f.Fd -Gate spec_review).action | Should -Be 'carry'
        [void](Sync-WfRevisions -FeatureDir $f.Fd)
        (Get-State $f).gates.spec_review.status | Should -Be 'stale'
        (Get-WfGateDispatchDecision -FeatureDir $f.Fd -Gate spec_review).action | Should -Be 'carry'
    }
    It 'asks after a failed review once the cap is used, and an override settles it' {
        [void](Set-WfGateStatus -FeatureDir $f.Fd -Gate spec_review -Status 'NO-GO')
        Set-Content (Join-Path $f.Fd 'spec.md') 'v2'
        [void](Sync-WfRevisions -FeatureDir $f.Fd)
        (Get-WfGateDispatchDecision -FeatureDir $f.Fd -Gate spec_review).action | Should -Be 'ask'
        [void](Set-WfGateStatus -FeatureDir $f.Fd -Gate spec_review -Status GO_WITH_GAPS -Override)
        (Get-WfGateDispatchDecision -FeatureDir $f.Fd -Gate spec_review).action | Should -Be 'skip'
        (Get-State $f).gates.spec_review.passes | Should -Be 1
    }
    It 'counts the same verdict for the same revision once' {
        1..2 | ForEach-Object { [void](Set-WfGateStatus -FeatureDir $f.Fd -Gate spec_review -Status GO) }
        (Get-State $f).gates.spec_review.passes | Should -Be 1
    }
}

Describe 'Units, batches and next step' {
    AfterEach { Remove-Item $f.Root -Recurse -Force }

    It 'stops a medium run once before implement and once before the PR' {
        $f = New-Feature medium native-ui
        $u = Get-Units $f 'discovery.specify'
        $stops = @($u | Where-Object { $_.type -eq 'gate_batch' -or $_.kind -eq 'human_gate' })
        $stops.Count | Should -Be 3   # before-implement, test_infra_proposal (skipped when ready), release
        ($stops | Where-Object id -eq 'before-implement').gates | Should -Be @('spec_signoff', 'architecture_signoff', 'start_implement')
        ($stops | Where-Object id -eq 'release').gates | Should -Be @('merge_ready', 'ux_acceptance')
        ($u | Where-Object step_id -eq 'release.ui_automation') | Should -Not -BeNullOrEmpty
        $u.IndexOf(($u | Where-Object id -eq 'release')) | Should -BeGreaterThan $u.IndexOf(($u | Where-Object step_id -eq 'release.customer_review_ux'))
    }
    It 'names agent and docs per unit' {
        $f = New-Feature high
        $u = Get-Units $f
        ($u | Where-Object id -eq 'discovery-write').agent | Should -Be 'wsa-worker'
        ($u | Where-Object id -eq 'discovery-write').docs.Count | Should -Be 2
        ($u | Where-Object step_id -eq 'release.tech_lead_review').agent | Should -Be 'tech-lead-review'
        ($u | Where-Object step_id -eq 'design.refine_plan').evaluate_target | Should -Be 'plan'
        foreach ($d in $u.docs | Where-Object { $_ }) { Test-Path $d | Should -BeTrue -Because $d }
    }
    It 'passes over batched gates and asks them at the last one' {
        $f = New-Feature medium
        (Complete-Unit $f @{ Phase = 'discovery.customer_review_spec' }).next | Should -Be 'design.plan'
        (Complete-Unit $f @{ Phase = 'execution.analyze' }).next | Should -Be 'execution.start_implement'
        $b = (Get-Units $f 'execution.start_implement')[0]
        $b.type | Should -Be 'gate_batch'
        $b.gates.Count | Should -Be 3
    }
    It 'replaces clarify with the grilling round' {
        $f = New-Feature medium -Grill
        $ids = @(Get-Units $f 'discovery.grill' | ForEach-Object { if ($_.step_id) { $_.step_id } else { $_.step_ids } })
        $ids[0] | Should -Be 'discovery.grill'
        $ids[1] | Should -Be 'discovery.specify'
        $ids | Should -Not -Contain 'discovery.clarify'
    }
    It 'leaves grilling off by default' {
        $f = New-Feature high
        @((Read-WfJson (Join-Path $f.Fd 'workflow.json')).pipeline_steps | Where-Object { $_.id -eq 'discovery.grill' -and $_.enabled }).Count | Should -Be 0
    }
    It 'rejects a batch with an agent step' {
        $f = New-Feature medium
        $s = (Read-WfJson (Join-Path $f.Fd 'workflow.json')).pipeline_steps
        Test-WfGateBatches -Steps $s -GateBatches @(@{ id = 'x'; step_ids = @('design.plan', 'design.architecture_signoff') }) | Should -Not -BeNullOrEmpty
    }
}

Describe 'Complete-Unit' {
    BeforeEach {
        $f = New-Feature medium
        Set-Content (Join-Path $f.Fd 'spec.md') 's'; Set-Content (Join-Path $f.Fd 'plan.md') "# Plan`n## Structure`n- src/a.cs"
        Set-Content (Join-Path $f.Fd 'acceptance-tests.md') '| US1-AC1 | T |'
        Set-Content (Join-Path $f.Fd 'tasks.md') "# Tasks`n## Phase 1: Setup`n- [ ] T001 [test-impact:none] make src/a.cs`n## Phase 2: US1`n- [ ] T002 [US1] [test-impact:unit-managed] test in src/b.cs"
    }
    AfterEach { Remove-Item $f.Root -Recurse -Force }

    It 'records a gate batch with one call and offers a fresh session before implement' {
        $r = Complete-Unit $f @{ Phase = 'discovery.spec_signoff,design.architecture_signoff,execution.start_implement'; Gate = 'spec_signoff,architecture_signoff,start_implement'; GateStatus = 'approve'; Decision = 'approved as a whole' }
        $r.next | Should -Be 'implement.phase'
        $r.wave | Should -Be 'Phase 1'
        Test-Path $r.brief | Should -BeTrue
        Get-Content $r.brief -Raw | Should -Match 'Invoke-Verify.ps1'
        $r.fresh_session | Should -BeTrue
        $s = Get-State $f
        foreach ($g in 'spec_signoff', 'architecture_signoff', 'start_implement') { $s.gates[$g].status | Should -Be 'approve'; $s.gates[$g].bound_revision | Should -Not -BeNullOrEmpty }
        @($s.history).Count | Should -Be 3
        $s.current_phase | Should -Be 'implement.phase'
        Get-Content (Join-Path $f.Fd 'context-pack.md') -Raw | Should -Match 'approved as a whole'
    }
    It 'walks the waves, then converge, then back for appended tasks, then verify' {
        $t = Join-Path $f.Fd 'tasks.md'
        (Get-Content $t -Raw) -replace '- \[ \] T001', '- [X] T001' | Set-Content $t
        $r = Complete-Unit $f @{ Phase = 'implement.phase'; Wave = 'Phase 1'; Commit = 'abc' }
        $r.next | Should -Be 'implement.phase'; $r.wave | Should -Be 'Phase 2'; $r.fresh_session | Should -BeFalse
        (Get-Content $t -Raw) -replace '- \[ \] T002', '- [X] T002' | Set-Content $t
        (Complete-Unit $f @{ Phase = 'implement.phase'; Wave = 'Phase 2' }).next | Should -Be 'implement.converge'
        Add-Content $t "## Phase 3: Convergence`n- [ ] T003 [test-impact:none] fix src/c.cs"
        (Complete-Unit $f @{ Phase = 'implement.converge' }).wave | Should -Be 'Phase 3'
        (Get-Content $t -Raw) -replace '- \[ \] T003', '- [X] T003' | Set-Content $t
        (Complete-Unit $f @{ Phase = 'implement.converge' }).next | Should -Be 'implement.verify'
    }
    It 'stays on the phase when the unit is blocked' {
        $r = Complete-Unit $f @{ Phase = 'implement.phase'; Status = 'blocked' }
        $r.next | Should -Be 'implement.phase'; $r.brief | Should -BeNullOrEmpty
        (Get-State $f).status | Should -Be 'blocked'
    }
    It 'reports a spec over the size limit' {
        Set-Content (Join-Path $f.Fd 'spec.md') ('x' * 40KB)
        (Complete-Unit $f @{ Phase = 'discovery.clarify' }).over_limit | Should -Match 'OVER LIMIT: spec.md'
    }
    It 'gives the next wave on resume without writing history' {
        $r = & (Join-Path $Scripts 'Get-NextWave.ps1') -FeatureDir $f.Fd | ConvertFrom-Json
        $r.wave | Should -Be 'Phase 1'; Test-Path $r.brief | Should -BeTrue
        @((Get-State $f).history).Count | Should -Be 0
    }
    It 'refuses a gate without a status' {
        { Complete-Unit $f @{ Phase = 'discovery.spec_review'; Gate = 'spec_review' } } | Should -Throw
    }
}

Describe 'Wave brief scenarios' {
    BeforeAll {
        $f = New-Feature
        Set-Content (Join-Path $f.Fd 'spec.md') @'
# Spec
### User Story 1
```gherkin
Background:
  Given company ALDER is open

Scenario: US1-AC1 - One
  When the trainee posts SI-1001
  Then the total is 25.00

@slow
Scenario Outline: US1-AC2 - Two
  When the terms are <days>
  Then they are rejected

  Examples:
    | days |
    | 366  |

Scenario: US1-AC3 - Three
  When three
  Then third result
```
### User Story 2
```gherkin
Scenario: US2-AC1 - Other story
  When four
  Then fourth result
```
- **FR-007**: The system MUST write a log line.
- **FR-008**: The system MUST not be copied.
'@
        Set-Content (Join-Path $f.Fd 'acceptance-tests.md') @'
| AC ID | MVP id | Test |
| --- | --- | --- |
| US1-AC1 | | row-one |
| US1-AC3 | | row-three |
| US2-AC1 | | row-other |
| FR-007 | | row-log |
'@
        Set-Content (Join-Path $f.Fd 'tasks.md') @'
# Tasks
## Phase 1: User Story 1
- [ ] T001 [US1] [test-impact:unit-managed] Tests (US1-AC1..US1-AC2, FR-007, FR-008) - `src/a.cs`
- [ ] T002 [US1] [test-impact:unit-managed] Test (US1-AC9) - `src/b.cs`
## Phase 2: User Story 2
- [ ] T003 [US2] [test-impact:unit-managed] Test (US2-AC1) - `src/c.cs`
'@
        $script:one = & (Join-Path $Scripts 'New-WaveBrief.ps1') -FeatureDir $f.Fd -Wave 'Phase 1' | ConvertFrom-Json
        $script:text = Get-Content $one.brief -Raw
        $script:two = Get-Content (& (Join-Path $Scripts 'New-WaveBrief.ps1') -FeatureDir $f.Fd -Wave 'Phase 2' | ConvertFrom-Json).brief -Raw
        Remove-Item $f.Root -Recurse -Force
    }
    It 'takes the steps of the wave scenarios from spec.md, also inside a range' {
        $text | Should -Match 'the total is 25\.00'
        $text | Should -Match '(?s)@slow\s+Scenario Outline: US1-AC2.*\| 366'
        $text | Should -Not -Match 'third result|fourth result|row-three|row-other'
    }
    It 'keeps the Background, only for its own story' {
        ([regex]::Matches($text, 'company ALDER is open')).Count | Should -Be 1
        $two | Should -Match 'fourth result'
        $two | Should -Not -Match 'ALDER'
    }
    It 'adds the requirement text only for a row keyed by a requirement' {
        $text | Should -Match 'row-log'
        $text | Should -Match 'MUST write a log line'
        $text | Should -Not -Match 'MUST not be copied'
    }
    It 'names a scenario id that the spec does not define' {
        $one.not_in_spec | Should -Be 'US1-AC9'
        $text | Should -Match 'NOT IN SPEC: US1-AC9\.'
    }
}

Describe 'Verify digest' {
    It 'is <want> for <name>' -ForEach @(
        @{ name = 'a green vstest run'; want = 'PASS'; text = @('Build succeeded.', 'Passed!  - Failed:     0, Passed:    12'); code = $null }
        @{ name = 'a failing vstest run'; want = 'FAIL'; text = @('Build succeeded.', 'Failed!  - Failed:     2, Passed:    12', '  Failed List_New_Appears'); code = $null }
        @{ name = 'a coloured Pester failure'; want = 'FAIL'; text = @("$([char]27)[91m[-] does a thing$([char]27)[0m 5ms", 'Tests Passed: 3, Failed: 1'); code = $null }
        @{ name = 'exit=1 after a successful build'; want = 'FAIL'; text = @('Build succeeded.', 'exit=1'); code = $null }
        @{ name = 'a compiler error'; want = 'FAIL'; text = @("a.cpp(3): error C2065: 'x': undeclared"); code = $null }
        @{ name = 'one assembly without a match beside one that passed'; want = 'PASS'; text = @('No test matches the given testcase filter `X` in a.dll', 'Test Run Successful.', 'Total tests: 4', '     Passed: 4'); code = $null }
        @{ name = 'a filter that matches nothing, exit 0'; want = 'FAIL'; text = @('Build succeeded.', 'No test matches the given testcase filter `X` in a.dll'); code = 0 }
        @{ name = 'Pester totals on separate lines'; want = 'PASS'; text = @('Tests Passed: 11, ', 'Failed: 0, '); code = $null }
        @{ name = 'a log that says nothing'; want = 'UNKNOWN'; text = @('hello'); code = $null }
        @{ name = 'text that looks fine but exit code 1'; want = 'FAIL'; text = @('Build succeeded.'); code = 1 }
        @{ name = 'exit code 0'; want = 'PASS'; text = @('hello'); code = 0 }
    ) {
        (Get-WfVerifyDigest -Lines $text -ExitCode $code).status | Should -Be $want
    }
    It 'cuts the error list and says how much is left' {
        $d = Get-WfVerifyDigest -Lines @(1..40 | ForEach-Object { "a.cs($_): error CS0103: x$_" }) -ExitCode 1 -MaxLines 10
        $d.errors.Count | Should -Be 10; $d.more | Should -Be 30
    }
}

Describe 'Invoke-Verify' {
    BeforeEach {
        $f = New-Feature
        Set-Content (Join-Path $f.Fd 'feature-env.ps1') '$env:WSA_CATALOG_DB = "wsa_catalog_wsa98"'
        New-Item -ItemType Directory (Join-Path $f.Repo 'build') | Out-Null
        Set-Content (Join-Path $f.Repo 'build/build.ps1') 'param($Configuration) "Build succeeded. $Configuration"; exit 0'
        git -C $f.Repo add build; git -C $f.Repo commit -q -m build
    }
    AfterEach { Remove-Item $f.Root -Recurse -Force }

    It 'runs in the worktree with the feature environment and keeps the output in the log' {
        $r = Invoke-Verify $f @('-Batch', 'green', '-Name', 'Phase 1-green', '-Impact', 'unit-managed', '-Command', '"db=$env:WSA_CATALOG_DB at=$(Split-Path -Leaf $PWD)"; "noise" * 3')
        $r.Code | Should -Be 0; $r.Text | Should -Match '^PASS'
        $r.Text | Should -Not -Match 'noise'
        Get-Content (Join-Path $f.Fd '.scratchpad/verify-Phase-1-green.log') -Raw | Should -Match 'db=wsa_catalog_wsa98 at=repo'
        (Get-State $f).test_session.last_impact | Should -Be 'unit-managed'
        (Get-State $f).test_session.final_verify | Should -BeNullOrEmpty
    }
    It 'fails on the exit code of a native command and shows the error line' {
        $r = Invoke-Verify $f @('-Batch', 'red', '-Impact', 'unit-managed', '-Command', '"Failed List_New_Appears"; cmd /c exit 3')
        $r.Code | Should -Be 1; $r.Text | Should -Match '^FAIL'; $r.Text | Should -Match 'List_New_Appears'
    }
    It 'fails on a throwing command' {
        (Invoke-Verify $f @('-Batch', 'green', '-Impact', 'build-only', '-Command', 'throw "boom"')).Code | Should -Be 1
    }
    It 'records a final verify with Debug, Release and the commit' {
        $r = Invoke-Verify $f @('-Batch', 'final', '-Impact', 'unit-managed', '-Command', 'cmd /c exit 0')
        $r.Code | Should -Be 0 -Because $r.Text
        $fv = (Get-State $f).test_session.final_verify
        $fv.status | Should -Be 'pass'
        $fv.commit | Should -Be (git -C $f.Repo rev-parse HEAD).Trim()
        (Get-State $f).test_session.last_build | Should -Be 'Debug+Release pass'
    }
    It 'records a failed final verify when only Release fails' {
        Set-Content (Join-Path $f.Repo 'build/build.ps1') 'param($Configuration) exit 1'; git -C $f.Repo commit -q -am broken
        (Invoke-Verify $f @('-Batch', 'final', '-Impact', 'unit-managed', '-Command', 'cmd /c exit 0')).Code | Should -Be 1
        (Get-State $f).test_session.final_verify.status | Should -Be 'fail'
    }
    It 'refuses a final verify on a dirty tree, and -Impact none on a ticket with tests' {
        (Invoke-Verify $f @('-Batch', 'final', '-Impact', 'none')).Text | Should -Match 'docs-only'
        Set-Content (Join-Path $f.Repo 'a.txt') 'changed'
        (Invoke-Verify $f @('-Batch', 'final', '-Impact', 'unit-managed', '-Command', 'cmd /c exit 0')).Text | Should -Match 'Commit the tracked changes'
        (Get-State $f).test_session.final_verify | Should -BeNullOrEmpty
    }
}

Describe 'Push checks' {
    BeforeEach {
        $f = New-Feature low
        $sha = Add-Commit $f 'src/a.cs' 'code'
        function Set-Ready($Sha) {
            [void](Set-WfGateStatus -FeatureDir $f.Fd -Gate tech_lead_review -Status merge_ready -BoundRevision $Sha)
            $s = Get-State $f; $s.test_session.final_verify = [ordered]@{ status = 'pass'; commit = $Sha }; Write-WfJson $s (Join-Path $f.Fd 'workflow-state.json')
        }
    }
    AfterEach { Remove-Item $f.Root -Recurse -Force }

    It 'names both missing steps, also at low risk' {
        $p = Get-WfReleaseProblems -FeatureDir $f.Fd
        $p.Count | Should -Be 2
        $p -join ';' | Should -Match 'tech_lead_review.*final verify'
    }
    It 'accepts evidence commits after the review, refuses code commits' {
        Set-Ready $sha
        Get-WfReleaseProblems -FeatureDir $f.Fd | Should -BeNullOrEmpty
        [void](Add-Commit $f 'docs/evidence/WSA-98/verify/r.txt' 'evidence')
        [void](Add-Commit $f 'docs/traceability/WSA-98.md' 'trace')
        Get-WfReleaseProblems -FeatureDir $f.Fd | Should -BeNullOrEmpty
        [void](Add-Commit $f 'src/b.cs' 'late')
        (Get-WfReleaseProblems -FeatureDir $f.Fd) -join ';' | Should -Match 'src/b.cs'
    }
    It 'refuses an override of a review that never ran' {
        Set-Ready $sha
        $s = Get-State $f; $s.gates.tech_lead_review = [ordered]@{ status = 'merge_ready_with_gaps'; bound_revision = $sha; override = $true }; Write-WfJson $s (Join-Path $f.Fd 'workflow-state.json')
        (Get-WfReleaseProblems -FeatureDir $f.Fd) -join ';' | Should -Match 'never ran'
    }
    It 'refuses a rewritten history' {
        Set-Ready $sha
        git -C $f.Repo commit -q --amend -m other
        (Get-WfReleaseProblems -FeatureDir $f.Fd) -join ';' | Should -Match 'history rewritten'
    }
    It 'blocks a real git push through the hook until both steps passed' {
        $origin = Join-Path $f.Root 'origin.git'; git init -q --bare $origin; git -C $f.Repo remote add origin $origin
        $dst = Join-Path $f.Repo '.agent'
        New-Item -ItemType Directory (Join-Path $dst 'workflow') -Force | Out-Null
        Copy-Item (Join-Path $Wf 'scripts') (Join-Path $dst 'workflow/scripts') -Recurse
        Copy-Item (Join-Path $Wf 'config.json') (Join-Path $dst 'workflow/config.json')
        Copy-Item (Join-Path $Wf '../hooks/pre-push') (Join-Path $f.Repo '.git/hooks/pre-push')
        $out = git -C $f.Repo push origin wsa-98-sample 2>&1 | Out-String
        $LASTEXITCODE | Should -Not -Be 0 -Because $out
        $out | Should -Match 'final verify'
        Set-Ready $sha
        $out = git -C $f.Repo push origin wsa-98-sample 2>&1 | Out-String
        $LASTEXITCODE | Should -Be 0 -Because $out
        git -C $f.Repo push -q origin wsa-98-sample:refs/heads/other 2>&1 | Out-Null
        $LASTEXITCODE | Should -Be 0
    }
}
