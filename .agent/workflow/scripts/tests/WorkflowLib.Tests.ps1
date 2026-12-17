#Requires -Version 7.2
# Run: Invoke-Pester .agent/workflow/scripts/tests
BeforeAll {
    Import-Module (Join-Path $PSScriptRoot '../WorkflowLib.psm1') -Force
    function New-TestFeature {
        $fd = Join-Path ([System.IO.Path]::GetTempPath()) ("wsa-test-" + [guid]::NewGuid().ToString('N').Substring(0, 8))
        New-Item -ItemType Directory -Path (Join-Path $fd 'reviews') -Force | Out-Null
        Copy-Item (Join-Path $PSScriptRoot '../../templates/workflow-state.initial.json') (Join-Path $fd 'workflow-state.json')
        return $fd
    }
}

Describe 'Revisions and gates' {
    BeforeEach { $fd = New-TestFeature }
    AfterEach { Remove-Item $fd -Recurse -Force }

    It 'first population never marks gates stale' {
        Set-Content (Join-Path $fd 'spec.md') 'v1'
        Set-WfGateStatus -FeatureDir $fd -Gate spec_review -Status 'GO' | Out-Null
        $r = Sync-WfRevisions -FeatureDir $fd
        $r.changed | Should -BeNullOrEmpty
        (Read-WfJson (Join-Path $fd 'workflow-state.json')).gates.spec_review.status | Should -Be 'GO'
    }

    It 'spec change marks spec gates stale but leaves pending gates alone' {
        Set-Content (Join-Path $fd 'spec.md') 'v1'
        [void](Sync-WfRevisions -FeatureDir $fd)
        Set-WfGateStatus -FeatureDir $fd -Gate spec_review -Status 'GO WITH GAPS' | Out-Null
        Set-Content (Join-Path $fd 'spec.md') 'v2'
        $r = Sync-WfRevisions -FeatureDir $fd
        $r.changed | Should -Contain 'spec.md'
        $s = Read-WfJson (Join-Path $fd 'workflow-state.json')
        $s.gates.spec_review.status | Should -Be 'stale'
        $s.gates.spec_signoff.status | Should -Be 'pending'
    }

    It 'normalizes status and binds composite revision for start_implement' {
        Set-Content (Join-Path $fd 'tasks.md') 't'
        Set-Content (Join-Path $fd 'acceptance-tests.md') 'a'
        $g = Set-WfGateStatus -FeatureDir $fd -Gate start_implement -Status 'approve'
        $g.bound_revision | Should -Match '^[0-9a-f]{64}:[0-9a-f]{64}$'
    }

    It 'dispatch skips only a passed gate with unchanged revision' {
        Set-Content (Join-Path $fd 'plan.md') 'p1'
        Set-WfGateStatus -FeatureDir $fd -Gate architect_review -Status 'approved' | Out-Null
        (Get-WfGateDispatchDecision -FeatureDir $fd -Gate architect_review).action | Should -Be 'skip'
        Set-Content (Join-Path $fd 'plan.md') 'p2'
        (Get-WfGateDispatchDecision -FeatureDir $fd -Gate architect_review).action | Should -Be 'dispatch'
        (Get-WfGateDispatchDecision -FeatureDir $fd -Gate tech_lead_review).action | Should -Be 'dispatch'
    }

    It 'ticking tasks.md checkboxes does not stale start_implement, editing a task does' {
        Set-Content (Join-Path $fd 'tasks.md') "- [ ] T001 a`n- [ ] T002 b"
        Set-Content (Join-Path $fd 'acceptance-tests.md') 'a'
        [void](Sync-WfRevisions -FeatureDir $fd)
        Set-WfGateStatus -FeatureDir $fd -Gate start_implement -Status approve | Out-Null
        Set-Content (Join-Path $fd 'tasks.md') "- [X] T001 a`n- [x] T002 b"
        (Sync-WfRevisions -FeatureDir $fd).stale_gates | Should -BeNullOrEmpty
        (Get-WfGateDispatchDecision -FeatureDir $fd -Gate start_implement).action | Should -Be 'skip'
        Set-Content (Join-Path $fd 'tasks.md') "- [X] T001 a`n- [x] T002 b changed"
        (Sync-WfRevisions -FeatureDir $fd).stale_gates | Should -Be @('start_implement')
    }

    It 'binds ux gates to spec plus ux_run_id' {
        Set-Content (Join-Path $fd 'spec.md') 's'
        (Get-WfGateDispatchDecision -FeatureDir $fd -Gate customer_review_ux).action | Should -Be 'dispatch'
        $g = Set-WfGateStatus -FeatureDir $fd -Gate customer_review_ux -Status GO -UxRunId 'ui-20260101-000000'
        $g.bound_revision | Should -Match ':ui-20260101-000000$'
        (Get-WfGateDispatchDecision -FeatureDir $fd -Gate customer_review_ux).action | Should -Be 'skip'
        $s = Read-WfJson (Join-Path $fd 'workflow-state.json'); $s.ux_run_id = 'ui-20260102-000000'; Write-WfJson $s (Join-Path $fd 'workflow-state.json')
        (Get-WfGateDispatchDecision -FeatureDir $fd -Gate customer_review_ux).action | Should -Be 'dispatch'
    }

    It 'appends history and moves current phase' {
        Add-WfHistory -FeatureDir $fd -Phase 'discovery.specify' -Skill 'sdd-specify' -SetCurrentPhase 'discovery.clarify' | Out-Null
        $s = Read-WfJson (Join-Path $fd 'workflow-state.json')
        @($s.history).Count | Should -Be 1
        $s.current_phase | Should -Be 'discovery.clarify'
    }

    It 'records implement waves and commits' {
        Add-WfHistory -FeatureDir $fd -Phase 'implement.phase' -Wave 'US1' -Commit 'abc123' | Out-Null
        Add-WfHistory -FeatureDir $fd -Phase 'implement.phase' -Wave 'US1' | Out-Null
        $s = Read-WfJson (Join-Path $fd 'workflow-state.json')
        @($s.implement.completed_waves) | Should -Be @('US1')
        @($s.implement.commits).Count | Should -Be 1
        $s.implement.commits[0].sha | Should -Be 'abc123'
    }
}

Describe 'Evaluate-and-refine progress' {
    BeforeEach { $fd = New-TestFeature }
    AfterEach { Remove-Item $fd -Recurse -Force }

    It 'reports stalled when the artifact did not change' {
        Set-Content (Join-Path $fd 'spec.md') 'same'
        Set-Content (Join-Path $fd 'reviews/er-spec-01.md') "## Required changes`n1. [critical] fix A"
        [void](Test-WfErProgress -FeatureDir $fd -Artifact 'spec.md' -Iteration 1)
        Set-Content (Join-Path $fd 'reviews/er-spec-02.md') "## Required changes`n1. [important] fix B"
        (Test-WfErProgress -FeatureDir $fd -Artifact 'spec.md' -Iteration 2).stalled | Should -BeTrue
    }

    It 'reports minor-only exit and converging delta' {
        Set-Content (Join-Path $fd 'spec.md') 'v1'
        Set-Content (Join-Path $fd 'reviews/er-spec-01.md') "1. [critical] a`n2. [important] b"
        [void](Test-WfErProgress -FeatureDir $fd -Artifact 'spec.md' -Iteration 1)
        Set-Content (Join-Path $fd 'spec.md') 'v2'
        Set-Content (Join-Path $fd 'reviews/er-spec-02.md') "1. [minor] c"
        $r = Test-WfErProgress -FeatureDir $fd -Artifact 'spec.md' -Iteration 2
        $r.stalled | Should -BeFalse
        $r.minor_only_exit | Should -BeTrue
        $r.delta | Should -Be '-1 critical / -1 important / +1 minor'
    }
}

Describe 'Artifact index and id ranges' {
    It 'collapses consecutive ids' {
        Format-IdRanges @('FR-1', 'FR-2', 'FR-3', 'FR-5', 'T001', 'T002', 'US-1') | Should -Be 'FR-001..FR-003, FR-005; T001..T002; US-1'
    }
    It 'extracts gherkin scenario ids' {
        Format-IdRanges (Get-WfIds 'Scenario: US2-AC1 x US1-AC2 y US1-AC1 FR-004') | Should -Be 'FR-004; US1-AC1, US1-AC2, US2-AC1'
    }
    It 'reads <text> as <want>' -ForEach @(
        @{ text = 'US1-AC1..US1-AC4'; want = 'US1-AC1,US1-AC2,US1-AC3,US1-AC4' }
        @{ text = 'US1-AC2..AC4'; want = 'US1-AC2,US1-AC3,US1-AC4' }
        @{ text = 'US1-AC1 to AC3'; want = 'US1-AC1,US1-AC2,US1-AC3' }
        @{ text = 'US2-AC1, AC2 and AC7'; want = 'US2-AC1,US2-AC2,US2-AC7' }
        @{ text = 'US1-AC6/AC7'; want = 'US1-AC6,US1-AC7' }
        @{ text = 'US1-AC3, US2-AC1..AC2'; want = 'US1-AC3,US2-AC1,US2-AC2' }
        @{ text = 'US1-AC8..US2-AC2'; want = 'US1-AC8,US2-AC2' }
        @{ text = 'US1-AC1, AC-03 and CC56-AC7'; want = 'US1-AC1' }
    ) {
        (Get-WfScenarioIds $text) -join ',' | Should -Be $want
    }
    It 'writes an idempotent index' {
        $p = Join-Path ([System.IO.Path]::GetTempPath()) "idx-$([guid]::NewGuid().ToString('N')).md"
        Set-Content $p "# Spec`n## Requirements`n- FR-001 x`n- FR-002 y`n### Edge Cases`ntext"
        [void](Write-WfArtifactIndex -Path $p); $a = Get-Content $p -Raw
        [void](Write-WfArtifactIndex -Path $p); $b = Get-Content $p -Raw
        $a | Should -Be $b
        $a | Should -Match '- Requirements \(FR-001\.\.FR-002\)'
        ([regex]::Matches($a, '## Index')).Count | Should -Be 1
        Remove-Item $p
    }
}

Describe 'Pipeline steps and short circuits' {
    BeforeAll {
        $tiers = Read-WfJson (Join-Path $PSScriptRoot '../../profiles/_shared/risk-tiers.json')
        $ui = Read-WfJson (Join-Path $PSScriptRoot '../../profiles/native-ui.json')
        $data = Read-WfJson (Join-Path $PSScriptRoot '../../profiles/managed-data.json')
    }
    It 'treats off human gates as disabled (low tier)' {
        $steps = New-WfPipelineSteps -Profile $data -RiskTier low -RiskTiers $tiers
        ($steps | Where-Object id -eq 'discovery.spec_signoff').enabled | Should -BeFalse
        ($steps | Where-Object id -eq 'intake.workflow_approve').enabled | Should -BeTrue
    }
    It 'enables ui automation only for ui profiles' {
        $a = New-WfPipelineSteps -Profile $ui -RiskTier medium -RiskTiers $tiers
        $b = New-WfPipelineSteps -Profile $data -RiskTier medium -RiskTiers $tiers
        ($a | Where-Object id -eq 'release.ui_automation').enabled | Should -BeTrue
        ($b | Where-Object id -eq 'release.ui_automation').enabled | Should -BeFalse
        ($b | Where-Object id -eq 'release.ux_acceptance').enabled | Should -BeFalse
    }
    It 'rejects circuits with an enabled step in between or a gate' {
        $steps = New-WfPipelineSteps -Profile $data -RiskTier medium -RiskTiers $tiers
        $bad = @(@{ id = 'x'; step_ids = @('discovery.specify', 'discovery.refine_spec') })
        Test-WfShortCircuits -Steps $steps -Circuits $bad | Should -Not -BeNullOrEmpty
        $gate = @(@{ id = 'y'; step_ids = @('discovery.spec_review', 'discovery.spec_signoff') })
        (Test-WfShortCircuits -Steps $steps -Circuits $gate) -join ';' | Should -Match 'forbidden kind'
    }
    It 'builds execution units with default circuits' {
        $steps = New-WfPipelineSteps -Profile $data -RiskTier medium -RiskTiers $tiers
        $circ = (Read-WfJson (Join-Path $PSScriptRoot '../../profiles/_shared/default-short-circuits.json')).pipeline_short_circuits
        Test-WfShortCircuits -Steps $steps -Circuits $circ | Should -BeNullOrEmpty
        $units = Get-WfExecutionUnits -Steps $steps -Circuits $circ
        ($units | Where-Object { $_.type -eq 'short_circuit' }).Count | Should -Be 2
    }
}

Describe 'Profiles and owned paths' {
    It 'resolves a single layer' {
        (Resolve-WfProfile -OwnedPaths @('src/managed/Workshop.Data/Items/**')).profile_id | Should -Be 'managed-data'
    }
    It 'resolves cross-stack with union and highest tier' {
        $r = Resolve-WfProfile -OwnedPaths @('src/native/Workshop.Shell/Dialogs/ItemDlg.*', 'src/managed/Workshop.Data/Items/**', 'docs/x.md')
        $r.profile_id | Should -Be 'cross-stack'
        $r.layers | Should -Be @('native-ui', 'managed-data')
        $r.profile.ui_surface | Should -BeTrue
        $r.risk_tier | Should -Be 'medium'
    }
    It 'treats owned test projects as neutral' {
        $r = Resolve-WfProfile -OwnedPaths @('src/managed/Workshop.UI/Customers/**', 'tests/managed/Workshop.Core.Tests/Customers/**')
        $r.profile_id | Should -Be 'managed-ui'
        (Resolve-WfProfile -OwnedPaths @('src/native/Workshop.Shell/Item/**', 'tests/native/Workshop.Native.Tests/Item/**')).profile_id | Should -Be 'native-ui'
        (Resolve-WfProfile -OwnedPaths @('tests/managed/Workshop.Acceptance/E2E/**')).profile_id | Should -Be 'acceptance'
        (Resolve-WfProfile -OwnedPaths @('src/native/Workshop.Shell/Co/**', 'tests/managed/Workshop.Acceptance/Co/**')).profile_id | Should -Be 'native-ui'
        (Resolve-WfProfile -OwnedPaths @('tools/run-acceptance.ps1', 'tests/managed/Workshop.Acceptance/E2E/**')).layers | Should -Be @('build-infra', 'acceptance')
    }
    It 'reports owned paths that match no profile' {
        $r = Resolve-WfProfile -OwnedPaths @('src/native/Workshop.Interop/x.h', '**/CmdCompany.cpp', 'Directory.Build.props')
        $r.unmatched | Should -Be @('src/native/Workshop.Interop/x.h')
        $r.layers | Should -Be @('build-infra')
    }
    It 'falls back to docs' {
        (Resolve-WfProfile -OwnedPaths @('docs/trainee-guide.md')).profile_id | Should -Be 'docs'
    }
    It 'matches globs' {
        'src/a/b/c.cpp' | Should -Match (ConvertTo-WfGlobRegex 'src/a/**')
        'src/a/c.cpp' | Should -Match (ConvertTo-WfGlobRegex 'src/a/*.cpp')
        'src/a/b/c.cpp' | Should -Not -Match (ConvertTo-WfGlobRegex 'src/a/*.cpp')
        'res/ids_item.h' | Should -Match (ConvertTo-WfGlobRegex 'res/ids_*.h')
    }
    It 'parses owned paths and dependencies from an issue body' {
        $body = "- **Owns (exclusive):** ``src/native/Workshop.Shell/Dialogs/ItemDlg.*``, ``tests/managed/Workshop.Acceptance/Items/**```n**Depends on:** #4, #5 · **Blocks:** #13"
        Get-WfOwnedPathsFromBody $body | Should -Be @('src/native/Workshop.Shell/Dialogs/ItemDlg.*', 'tests/managed/Workshop.Acceptance/Items/**')
        Get-WfDependsFromBody $body | Should -Be @(4, 5)
    }
    It 'ignores parenthesized asides and widens bare names' {
        $body = "- **Owns:** ``src/native/Workshop.NativeData/**`` (except the ``AdoError.*`` files), the handler in ``CmdCompany.cpp``, ``/README.md``, every ``*.vcxproj``"
        Get-WfOwnedPathsFromBody $body | Should -Be @('src/native/Workshop.NativeData/**', '**/CmdCompany.cpp', 'README.md', '**/*.vcxproj')
        'src/native/Workshop.Shell/CmdCompany.cpp' | Should -Match (ConvertTo-WfGlobRegex '**/CmdCompany.cpp')
        'Workshop.sln' | Should -Match (ConvertTo-WfGlobRegex '**/Workshop.sln')
    }
}

Describe 'Scripts' {
    It 'every script parses' {
        $bad = foreach ($f in Get-ChildItem (Join-Path $PSScriptRoot '..') -Filter *.ps1) {
            $errs = $null
            [void][System.Management.Automation.Language.Parser]::ParseFile($f.FullName, [ref]$null, [ref]$errs)
            if ($errs) { "$($f.Name): $($errs[0].Message)" }
        }
        $bad | Should -BeNullOrEmpty
    }
    It 'Get-ExecutionUnits resumes at the next enabled step and cuts circuits' {
        $fd = New-TestFeature
        $tiers = Read-WfJson (Join-Path $PSScriptRoot '../../profiles/_shared/risk-tiers.json')
        $data = Read-WfJson (Join-Path $PSScriptRoot '../../profiles/managed-data.json')
        $steps = New-WfPipelineSteps -Profile $data -RiskTier low -RiskTiers $tiers
        $circ = (Read-WfJson (Join-Path $PSScriptRoot '../../profiles/_shared/default-short-circuits.json')).pipeline_short_circuits
        Write-WfJson ([ordered]@{ pipeline_steps = $steps; pipeline_short_circuits = @(Remove-WfDisabledFromCircuits -Steps $steps -Circuits $circ) }) (Join-Path $fd 'workflow.json')
        $script = Join-Path $PSScriptRoot '../Get-ExecutionUnits.ps1'
        $u = & $script -FeatureDir $fd -From 'discovery.clarify' | ConvertFrom-Json
        $u[0].type | Should -Be 'single'
        $u[0].step_id | Should -Be 'discovery.clarify'
        $u = & $script -FeatureDir $fd -From 'discovery.customer_review_spec' | ConvertFrom-Json
        $u.Count | Should -BeGreaterThan 0
        $first = if ($u[0].type -eq 'single') { $u[0].step_id } else { $u[0].step_ids[0] }
        ($steps | Where-Object id -eq $first).order | Should -BeGreaterThan ($steps | Where-Object id -eq 'discovery.customer_review_spec').order
        Remove-Item $fd -Recurse -Force
    }
}

Describe 'Owned paths against a real repository' {
    BeforeAll {
        $root = Join-Path ([System.IO.Path]::GetTempPath()) ("wsa-git-" + [guid]::NewGuid().ToString('N').Substring(0, 8))
        $origin = Join-Path $root 'origin.git'; $repo = Join-Path $root 'repo'; $other = Join-Path $root 'other'
        git init --bare -q -b developemnt $origin
        git clone -q $origin $repo 2>$null
        foreach ($r in $repo) { git -C $r config user.email t@example.invalid; git -C $r config user.name t }
        Set-Content (Join-Path $repo 'README.md') 'r'; git -C $repo add README.md; git -C $repo commit -q -m init; git -C $repo push -q origin developemnt 2>$null
        git -C $repo checkout -q -b wsa-14-item
        New-Item -ItemType Directory (Join-Path $repo 'src/native/Workshop.Shell/Item') -Force | Out-Null
        Set-Content (Join-Path $repo 'src/native/Workshop.Shell/Item/ItemDlg.cpp') 'x'
        git -C $repo add .; git -C $repo commit -q -m 'WSA-14 - item'
        # another ticket merges on the remote after this branch was cut
        git clone -q $origin $other 2>$null
        git -C $other config user.email t@example.invalid; git -C $other config user.name t
        New-Item -ItemType Directory (Join-Path $other 'db') -Force | Out-Null
        Set-Content (Join-Path $other 'db/schema.sql') 's'; git -C $other add .; git -C $other commit -q -m 'WSA-06'; git -C $other push -q origin developemnt 2>$null
        git -C $repo fetch -q origin
        $fd = New-TestFeature
        Write-WfJson ([ordered]@{ ticket_key = 'WSA-14'; worktree = ($repo -replace '\\', '/'); base_branch = 'developemnt'; owned_paths = @('src/native/Workshop.Shell/Item/**') }) (Join-Path $fd 'workflow.json')
    }
    AfterAll { Remove-Item $root -Recurse -Force -ErrorAction SilentlyContinue; Remove-Item $fd -Recurse -Force -ErrorAction SilentlyContinue }

    It 'ignores files merged on the remote base after the branch was cut' {
        $r = Test-WfOwnedPaths -FeatureDir $fd
        $r.ok | Should -BeTrue
        $r.checked | Should -Be 1
    }
    It 'flags an edit outside owned paths, including untracked files' {
        Set-Content (Join-Path $repo 'README.md') 'changed'
        Set-Content (Join-Path $repo 'stray.txt') 'x'
        $r = Test-WfOwnedPaths -FeatureDir $fd
        $r.violations | Should -Be @('README.md', 'stray.txt')
        git -C $repo checkout -q -- README.md; Remove-Item (Join-Path $repo 'stray.txt')
    }
    It 'binds tech_lead_review to HEAD and skips it until HEAD moves' {
        Set-WfGateStatus -FeatureDir $fd -Gate tech_lead_review -Status merge_ready | Out-Null
        (Get-WfGateDispatchDecision -FeatureDir $fd -Gate tech_lead_review).action | Should -Be 'skip'
        Set-Content (Join-Path $repo 'src/native/Workshop.Shell/Item/ItemDlg.cpp') 'y'
        git -C $repo commit -q -am 'WSA-14 - refine'
        (Get-WfGateDispatchDecision -FeatureDir $fd -Gate tech_lead_review).action | Should -Be 'dispatch'
    }
}

Describe 'Graphify graph of src/' {
    BeforeAll {
        # A stand-in for the graphify CLI: logs its arguments and working folder, writes graphify-out/graph.json
        # in the working folder, and exits with $env:FAKE_GRAPHIFY_EXIT (default 0).
        $script:fakeDir = Join-Path ([System.IO.Path]::GetTempPath()) ("wsa-fakegfy-" + [guid]::NewGuid().ToString('N').Substring(0, 8))
        New-Item -ItemType Directory -Path $fakeDir -Force | Out-Null
        $script:fakeLog = Join-Path $fakeDir 'calls.log'
        $script:fake = Join-Path $fakeDir 'graphify.ps1'
        Set-Content $fake @'
Add-Content -LiteralPath $env:FAKE_GRAPHIFY_LOG -Value ("{0}|{1}" -f (Get-Location).Path, ($args -join ' '))
if ($env:FAKE_GRAPHIFY_BREAK) { Set-Content graphify-out/graph.json '{' }
if ($env:FAKE_GRAPHIFY_EXIT -and $env:FAKE_GRAPHIFY_EXIT -ne '0') { exit [int]$env:FAKE_GRAPHIFY_EXIT }
New-Item -ItemType Directory -Path graphify-out -Force | Out-Null
Set-Content graphify-out/graph.json ('{"nodes":[],"by":"' + $args[0] + '"}')
exit 0
'@
        function New-GraphFeature {
            $root = Join-Path ([System.IO.Path]::GetTempPath()) ("wsa-gfy-" + [guid]::NewGuid().ToString('N').Substring(0, 8))
            $main = Join-Path $root 'main'; $wt = Join-Path $root 'wt'; $fd = Join-Path $root 'fd'
            New-Item -ItemType Directory -Path (Join-Path $main 'src/graphify-out/cache'), (Join-Path $wt 'src/native'), $fd -Force | Out-Null
            Set-Content (Join-Path $main 'src/graphify-out/graph.json') '{"nodes":["main"]}'
            Set-Content (Join-Path $main 'src/graphify-out/cache/a.json') 'cache'
            Copy-Item (Join-Path $PSScriptRoot '../../templates/workflow-state.initial.json') (Join-Path $fd 'workflow-state.json')
            Write-WfJson ([ordered]@{ ticket_key = 'WSA-09'; issue_number = 9; repo_root = $main; worktree = $wt; branch = 'wsa-09-posting-dll'; feature_dir = $fd; base_branch = 'developemnt'; profile = 'native-core'; layers = @('native-core'); risk_tier = 'high'; tdd_mode = 'wave'; ui_surface = $false; primary_verification = @('unit-native'); owned_paths = @(); rules = @(); environment = [ordered]@{ WSA_CATALOG_DB = 'wsa_catalog_wsa09' } }) (Join-Path $fd 'workflow.json')
            return [pscustomobject]@{ root = $root; main = $main; wt = $wt; fd = $fd }
        }
    }
    AfterAll { Remove-Item $fakeDir -Recurse -Force -ErrorAction SilentlyContinue }
    BeforeEach {
        $f = New-GraphFeature
        $env:WSA_GRAPHIFY_EXE = $fake; $env:FAKE_GRAPHIFY_LOG = $fakeLog; $env:FAKE_GRAPHIFY_EXIT = '0'
        Remove-Item $fakeLog -ErrorAction SilentlyContinue
    }
    AfterEach {
        Remove-Item $f.root -Recurse -Force -ErrorAction SilentlyContinue
        Remove-Item Env:WSA_GRAPHIFY_EXE, Env:FAKE_GRAPHIFY_LOG, Env:FAKE_GRAPHIFY_EXIT -ErrorAction SilentlyContinue
    }

    It 'config enables one src scope' {
        $gc = Get-WfGraphifyConfig
        $gc.enabled | Should -BeTrue
        $gc.scopes | Should -Be @('src')
    }

    It 'seeds the worktree graph, records it and puts it on the context pack' {
        $r = Initialize-WfFeatureGraph -FeatureDir $f.fd -NoUpdate
        $r.status | Should -Be 'ready'
        $r.scopes[0].status | Should -Be 'seeded'
        Get-Content (Join-Path $f.wt 'src/graphify-out/graph.json') | Should -Be '{"nodes":["main"]}'
        Test-Path (Join-Path $f.wt 'src/graphify-out/cache/a.json') | Should -BeTrue
        Test-Path (Join-Path $f.wt 'src/graphify-out/graphify-out') | Should -BeFalse
        (Read-WfJson (Join-Path $f.fd 'graphify-scopes.json')).graph | Should -Be $r.scopes[0].worktree_graph
        Get-WfFeatureGraph $f.fd | Should -Be $r.scopes[0].worktree_graph
        Get-Content (Update-WfContextPack $f.fd) -Raw | Should -Match ([regex]::Escape("GRAPH: $($r.scopes[0].worktree_graph)"))
        Test-Path $fakeLog | Should -BeFalse   # -NoUpdate: copy only
    }

    It 'keeps an existing worktree graph unless -Force, and copies again with -Force' {
        [void](Initialize-WfFeatureGraph -FeatureDir $f.fd -NoUpdate)
        Set-Content (Join-Path $f.wt 'src/graphify-out/graph.json') 'worktree'
        (Initialize-WfFeatureGraph -FeatureDir $f.fd -NoUpdate).scopes[0].status | Should -Be 'present'
        Get-Content (Join-Path $f.wt 'src/graphify-out/graph.json') | Should -Be 'worktree'
        (Initialize-WfFeatureGraph -FeatureDir $f.fd -Force -NoUpdate).scopes[0].status | Should -Be 'seeded'
        Get-Content (Join-Path $f.wt 'src/graphify-out/graph.json') | Should -Be '{"nodes":["main"]}'
    }

    It 'skips without failing when the main checkout has no graph' {
        Remove-Item (Join-Path $f.main 'src/graphify-out') -Recurse -Force
        $r = Initialize-WfFeatureGraph -FeatureDir $f.fd
        $r.status | Should -Be 'skipped'
        $r.scopes[0].reason | Should -Match 'no graph on the main checkout'
        Get-WfFeatureGraph $f.fd | Should -BeNullOrEmpty
        Get-Content (Update-WfContextPack $f.fd) -Raw | Should -Match 'GRAPH: none'
    }

    It 'refuses to copy into a git worktree that does not ignore graphify-out/' {
        git -C $f.wt init -q
        $r = Initialize-WfFeatureGraph -FeatureDir $f.fd
        $r.scopes[0].status | Should -Be 'skipped'
        $r.scopes[0].reason | Should -Match 'not gitignored'
        Test-Path (Join-Path $f.wt 'src/graphify-out') | Should -BeFalse
        Set-Content (Join-Path $f.wt '.gitignore') 'graphify-out/'
        (Initialize-WfFeatureGraph -FeatureDir $f.fd).scopes[0].status | Should -Be 'seeded'
    }

    It 'writes nothing with -WhatIf' {
        $r = Initialize-WfFeatureGraph -FeatureDir $f.fd -WhatIf
        $r.scopes[0].status | Should -Be 'whatif'
        Test-Path (Join-Path $f.wt 'src/graphify-out') | Should -BeFalse
        Test-Path (Join-Path $f.fd 'graphify-scopes.json') | Should -BeFalse
    }

    It 'updates the copy in the worktree scope by default' {
        $r = Initialize-WfFeatureGraph -FeatureDir $f.fd
        $r.scopes[0].update | Should -Be 'updated'
        $call = Get-Content $fakeLog
        $call | Should -HaveCount 1
        $call | Should -BeLike ('*|update .')
        ($call -split '\|')[0] -replace '\\', '/' | Should -Be ((Join-Path $f.wt 'src') -replace '\\', '/')
    }

    It 'goes back to the copied graph when the update fails, and stays usable' {
        $env:FAKE_GRAPHIFY_EXIT = '3'; $env:FAKE_GRAPHIFY_BREAK = '1'
        try { $r = Initialize-WfFeatureGraph -FeatureDir $f.fd } finally { Remove-Item Env:FAKE_GRAPHIFY_BREAK }
        $r.status | Should -Be 'ready'
        $r.scopes[0].update | Should -Be 'update_failed'
        $r.scopes[0].reason | Should -Match 'update failed'
        Get-Content (Join-Path $f.wt 'src/graphify-out/graph.json') | Should -Be '{"nodes":["main"]}'
        Get-WfFeatureGraph $f.fd | Should -Be $r.scopes[0].worktree_graph
    }

    It 'keeps the copy when graphify is not installed' {
        Mock -ModuleName WorkflowLib Get-WfGraphifyExe { $null }
        $r = Initialize-WfFeatureGraph -FeatureDir $f.fd
        $r.status | Should -Be 'ready'
        $r.scopes[0].update | Should -Be 'graphify_not_on_path'
    }

    It 'says how far the main graph is behind the base branch' {
        git init -q -b developemnt $f.main
        git -C $f.main config user.email t@example.invalid; git -C $f.main config user.name t
        Set-Content (Join-Path $f.main '.gitignore') 'graphify-out/'
        Set-Content (Join-Path $f.main 'src/a.cs') '1'; git -C $f.main add .; git -C $f.main commit -q -m one
        $sha = (git -C $f.main rev-parse HEAD).Trim()
        $g = Join-Path $f.main 'src/graphify-out/graph.json'
        Get-WfGraphState -RepoRoot $f.main -BaseRef HEAD | Should -Match '^src: age unknown'
        Set-Content $g ('{"nodes":[],"built_at_commit":"' + $sha + '"}')
        Get-WfGraphState -RepoRoot $f.main -BaseRef HEAD | Should -Match '^src: current; .*refreshed at intake'
        Set-Content (Join-Path $f.main 'b.txt') '1'; Set-Content (Join-Path $f.main 'src/b.cs') '1'
        git -C $f.main add .; git -C $f.main commit -q -m two
        Get-WfGraphState -RepoRoot $f.main -BaseRef HEAD | Should -Match '^src: 1 changed file'
        Remove-Item $g
        Get-WfGraphState -RepoRoot $f.main -BaseRef HEAD | Should -Match '^src: none'
    }

    It 'builds a missing graph only with -Build, offline and code-only' {
        Remove-Item (Join-Path $f.main 'src/graphify-out') -Recurse -Force
        (Update-WfGraph -RepoRoot $f.main).status | Should -Be 'skipped'
        Test-Path $fakeLog | Should -BeFalse
        $r = Update-WfGraph -RepoRoot $f.main -Build
        $r.action | Should -Be 'build'
        $r.status | Should -Be 'built'
        Get-Content $fakeLog | Should -BeLike '*|extract . --code-only'
        Test-Path (Join-Path $f.main 'src/graphify-out/graph.json') | Should -BeTrue
    }

    It 'updates an existing graph, reports failures and a missing graphify' {
        (Update-WfGraph -RepoRoot $f.main).status | Should -Be 'updated'
        $env:FAKE_GRAPHIFY_EXIT = '3'
        $r = Update-WfGraph -RepoRoot $f.main
        $r.status | Should -Be 'update_failed'
        $r.exit_code | Should -Be 3
        Mock -ModuleName WorkflowLib Get-WfGraphifyExe { $null }
        (Update-WfGraph -RepoRoot $f.main).status | Should -Be 'graphify_not_on_path'
    }

    It 'adds prepare_workspace right after workflow_approve, enabled while graphify is on' {
        $tiers = Read-WfJson (Join-Path $PSScriptRoot '../../profiles/_shared/risk-tiers.json')
        $data = Read-WfJson (Join-Path $PSScriptRoot '../../profiles/managed-data.json')
        $steps = @(New-WfPipelineSteps -Profile $data -RiskTier low -RiskTiers $tiers)
        $i = [array]::IndexOf(@($steps.id), 'intake.prepare_workspace')
        $steps[$i - 1].id | Should -Be 'intake.workflow_approve'
        $steps[$i].kind | Should -Be 'script'
        $steps[$i].enabled | Should -BeTrue
        (Read-WfJson (Join-Path $PSScriptRoot '../../phases.json')).phases.Contains('intake.prepare_workspace') | Should -BeTrue
    }
}
