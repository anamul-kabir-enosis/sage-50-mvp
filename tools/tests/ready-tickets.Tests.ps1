#Requires -Version 7.2

Describe 'ready-tickets' {
    BeforeAll {
        $script = Join-Path $PSScriptRoot '..' 'ready-tickets.ps1'
        $repo = 'example-owner/example-repo'

        $savedEnv = @{
            GH_TOKEN           = $env:GH_TOKEN
            GH_CONFIG_DIR      = $env:GH_CONFIG_DIR
            GH_PROMPT_DISABLED = $env:GH_PROMPT_DISABLED
        }
        $ghConfigDir = Join-Path ([System.IO.Path]::GetTempPath()) ('wsa-ready-tickets-' + [guid]::NewGuid().ToString('N'))
        New-Item -ItemType Directory -Path $ghConfigDir | Out-Null
        $env:GH_TOKEN = 'offline-invalid'
        $env:GH_CONFIG_DIR = $ghConfigDir
        $env:GH_PROMPT_DISABLED = '1'

        Mock gh { throw "UNMOCKED gh call: $args" }

        function New-FixtureIssue {
            param(
                [Parameter(Mandatory)][int]$Number,
                [Parameter(Mandatory)][AllowEmptyString()][string]$Body,
                [string]$Title = "Fixture task $Number"
            )
            [pscustomobject]@{ number = $Number; title = $Title; body = $Body }
        }

        # G2: gh issue list --state open --label status:blocked --json number,title,body
        function New-BlockedIssuesJson {
            param([object[]]$Issues = @())
            ConvertTo-Json -InputObject @($Issues) -Depth 5 -AsArray
        }

        # G3: gh issue list --state all --json number,state
        function New-IssueStatesJson {
            param([hashtable]$States = @{})
            $items = foreach ($number in ($States.Keys | Sort-Object)) {
                [pscustomobject]@{ number = [int]$number; state = $States[$number] }
            }
            ConvertTo-Json -InputObject @($items) -Depth 5 -AsArray
        }

        # G4: gh label list --search agent:ready --json name
        function New-LabelListJson {
            param([string[]]$Names = @())
            $items = foreach ($name in $Names) { [pscustomobject]@{ name = $name } }
            ConvertTo-Json -InputObject @($items) -Depth 5 -AsArray
        }

        # Registers the G1-G4 read mocks and a successful W1/W2 edit mock for one board.
        # Success mocks set no exit code: the tool resets $global:LASTEXITCODE before every gh call.
        function Set-BoardMock {
            param(
                [object[]]$Blocked = @(),
                [hashtable]$States = @{},
                [string[]]$Labels = @('agent:ready'),
                [switch]$AuthFails
            )
            if ($AuthFails) {
                Mock gh { $global:LASTEXITCODE = 1; 'You are not logged into any GitHub hosts. To log in, run: gh auth login' } -ParameterFilter { $args[0] -eq 'auth' -and $args[1] -eq 'status' }
            }
            else {
                Mock gh { 'Logged in to github.com account example-user' } -ParameterFilter { $args[0] -eq 'auth' -and $args[1] -eq 'status' }
            }
            $blockedJson = New-BlockedIssuesJson -Issues $Blocked
            $statesJson = New-IssueStatesJson -States $States
            $labelsJson = New-LabelListJson -Names $Labels
            Mock gh { $blockedJson }.GetNewClosure() -ParameterFilter { $args[0] -eq 'issue' -and $args[1] -eq 'list' -and $args -contains 'status:blocked' }
            Mock gh { $statesJson }.GetNewClosure() -ParameterFilter { $args[0] -eq 'issue' -and $args[1] -eq 'list' -and $args -notcontains 'status:blocked' }
            Mock gh { $labelsJson }.GetNewClosure() -ParameterFilter { $args[0] -eq 'label' -and $args[1] -eq 'list' }
            Mock gh { '' } -ParameterFilter { $args[0] -eq 'issue' -and $args[1] -eq 'edit' }
        }

        function Invoke-ReadyTickets {
            param([hashtable]$Parameters = @{})
            $global:LASTEXITCODE = 0
            $records = & $script @Parameters 2>&1
            $exitCode = $global:LASTEXITCODE
            [pscustomobject]@{
                ExitCode = $exitCode
                Output   = @($records | Where-Object { $_ -isnot [System.Management.Automation.ErrorRecord] } | ForEach-Object { "$_" })
                Errors   = @($records | Where-Object { $_ -is [System.Management.Automation.ErrorRecord] } | ForEach-Object { "$_" })
            }
        }
    }

    AfterAll {
        $env:GH_TOKEN = $savedEnv.GH_TOKEN
        $env:GH_CONFIG_DIR = $savedEnv.GH_CONFIG_DIR
        $env:GH_PROMPT_DISABLED = $savedEnv.GH_PROMPT_DISABLED
        if ($ghConfigDir -and (Test-Path -LiteralPath $ghConfigDir)) {
            Remove-Item -LiteralPath $ghConfigDir -Recurse -Force
        }
    }

    Context 'DryRun' {
        It 'DryRun_AllDependenciesClosed_ListsUnblockAndEditsNothing' -Tag 'US4-AC1' {
            $issue = New-FixtureIssue -Number 3 -Body "Fixture task body.`n`n> **Depends on:** #2 `u{00B7} **Blocks:** #4, #6`n"
            Set-BoardMock -Blocked @($issue) -States @{ 2 = 'CLOSED' }

            $run = Invoke-ReadyTickets -Parameters @{ Repo = $repo; DryRun = $true }

            $run.ExitCode | Should -Be 0
            @($run.Output -match ('^#3 unblock \| ' + [regex]::Escape($issue.title) + ' \| ')).Count | Should -Be 1
            $run.Output | Should -Contain 'summary: examined=1 unblock=1 still-blocked=0 unparseable=0'
            Should -Invoke gh -ParameterFilter { $args -contains 'edit' } -Times 0 -Exactly
        }

        It 'DryRun_DependencyOpen_ReportsStillBlockedByOpenIssue' -Tag 'US4-AC2' {
            $issue = New-FixtureIssue -Number 4 -Body "> **Depends on:** #3 `u{00B7} **Blocks:** #5`n`nFixture task body.`n"
            Set-BoardMock -Blocked @($issue) -States @{ 3 = 'OPEN' }

            $run = Invoke-ReadyTickets -Parameters @{ Repo = $repo; DryRun = $true }

            $run.ExitCode | Should -Be 0
            @($run.Output -match ('^#4 still blocked \| ' + [regex]::Escape($issue.title) + ' \| .*#3 \(open\)')).Count | Should -Be 1
            @($run.Output -match '^#4 unblock').Count | Should -Be 0
            $run.Output | Should -Contain 'summary: examined=1 unblock=0 still-blocked=1 unparseable=0'
            Should -Invoke gh -ParameterFilter { $args -contains 'edit' } -Times 0 -Exactly
        }

        It 'DryRun_BlocksIssuesOpen_IgnoresBlocksAndUnblocks' -Tag 'US4-AC3' {
            $issue = New-FixtureIssue -Number 3 -Body "> **Depends on:** #2 `u{00B7} **Blocks:** #4, #6`n"
            Set-BoardMock -Blocked @($issue) -States @{ 2 = 'CLOSED'; 4 = 'OPEN'; 6 = 'OPEN' }

            $run = Invoke-ReadyTickets -Parameters @{ Repo = $repo; DryRun = $true }

            $run.ExitCode | Should -Be 0
            @($run.Output -match ('^#3 unblock \| ' + [regex]::Escape($issue.title) + ' \| depends on: #2 \(closed\)$')).Count | Should -Be 1
            $run.Output | Should -Contain 'summary: examined=1 unblock=1 still-blocked=0 unparseable=0'
        }

        It 'DryRun_DependsOnNone_Unblocks' -Tag 'US4-AC4' {
            $issue = New-FixtureIssue -Number 30 -Body "> **Depends on:** none `u{00B7} **Blocks:** #31`n"
            Set-BoardMock -Blocked @($issue) -States @{ 31 = 'OPEN' }

            $run = Invoke-ReadyTickets -Parameters @{ Repo = $repo; DryRun = $true }

            $run.ExitCode | Should -Be 0
            @($run.Output -match ('^#30 unblock \| ' + [regex]::Escape($issue.title) + ' \| depends on: none$')).Count | Should -Be 1
            Should -Invoke gh -ParameterFilter { $args -contains 'edit' } -Times 0 -Exactly
        }

        It 'DryRun_IssueNumberAfterBlocks_IsNotADependency' -Tag 'US4-AC10' {
            $issue = New-FixtureIssue -Number 22 -Body "> **Depends on:** #21 `u{00B7} **Blocks:** none (closes the epic #1)`n"
            Set-BoardMock -Blocked @($issue) -States @{ 1 = 'OPEN'; 21 = 'CLOSED' }

            $run = Invoke-ReadyTickets -Parameters @{ Repo = $repo; DryRun = $true }

            $run.ExitCode | Should -Be 0
            @($run.Output -match ('^#22 unblock \| ' + [regex]::Escape($issue.title) + ' \| depends on: #21 \(closed\)$')).Count | Should -Be 1
        }

        It 'DryRun_IssueListAtLimit_FailsNotAllExamined' -Tag 'T-R1', 'FR-021' {
            $issues = foreach ($number in 1..1000) { New-FixtureIssue -Number $number -Body '> **Depends on:** none' }
            Set-BoardMock -Blocked $issues -States @{}

            $run = Invoke-ReadyTickets -Parameters @{ Repo = $repo; DryRun = $true }

            $run.ExitCode | Should -Be 2
            ($run.Errors -join "`n") | Should -Match 'not all examined'
            @($run.Output -match '^#\d+ ').Count | Should -Be 0
            Should -Invoke gh -ParameterFilter { $args -contains 'edit' } -Times 0 -Exactly
        }

        It 'DryRun_DependsOnWordsInProse_AreNotADependsOnLine' -Tag 'T-P1', 'FR-021' {
            $body = "The report in #19 depends on them, see also #7.`n`n> **Depends on:** #2 `u{00B7} **Blocks:** none`n"
            $issue = New-FixtureIssue -Number 17 -Body $body
            Set-BoardMock -Blocked @($issue) -States @{ 2 = 'CLOSED'; 7 = 'OPEN'; 19 = 'OPEN' }

            $run = Invoke-ReadyTickets -Parameters @{ Repo = $repo; DryRun = $true }

            $run.ExitCode | Should -Be 0
            @($run.Output -match ('^#17 unblock \| ' + [regex]::Escape($issue.title) + ' \| depends on: #2 \(closed\)$')).Count | Should -Be 1
        }

        It 'DryRun_IssueFormDependsOnSection_ReadsEveryListedDependency' -Tag 'US5-AC4' {
            $body = @(
                '### Key', '', 'WSA-40', '',
                '### Goal', '', 'Fixture goal for the agent task form.', '',
                '### Depends on', '', '#3, #5', '',
                '### Owned paths', '', 'src/example/**'
            ) -join "`n"
            $issue = New-FixtureIssue -Number 40 -Body $body
            Set-BoardMock -Blocked @($issue) -States @{ 3 = 'CLOSED'; 5 = 'CLOSED' }

            $run = Invoke-ReadyTickets -Parameters @{ Repo = $repo; DryRun = $true }

            $run.ExitCode | Should -Be 0
            @($run.Output -match ('^#40 unblock \| ' + [regex]::Escape($issue.title) + ' \| depends on: #3 \(closed\), #5 \(closed\)$')).Count | Should -Be 1
        }

        It 'DryRun_PlainDependsOnLine_ReadsDependencies' -Tag 'FR-021', 'FR-023' {
            $issue = New-FixtureIssue -Number 41 -Body "Fixture task body.`n`nDepends on: #2 | Blocks: #4`n"
            Set-BoardMock -Blocked @($issue) -States @{ 2 = 'CLOSED'; 4 = 'OPEN' }

            $run = Invoke-ReadyTickets -Parameters @{ Repo = $repo; DryRun = $true }

            $run.ExitCode | Should -Be 0
            @($run.Output -match ('^#41 unblock \| ' + [regex]::Escape($issue.title) + ' \| depends on: #2 \(closed\)$')).Count | Should -Be 1
            $run.Output | Should -Contain 'summary: examined=1 unblock=1 still-blocked=0 unparseable=0'
        }

        It 'DryRun_ProseLineStartsWithDependsOn_ReadsLaterBoardLine' -Tag 'FR-021', 'FR-023' {
            $body = "Depends on how the board looks.`n`n> **Depends on:** #2 `u{00B7} **Blocks:** none`n"
            $issue = New-FixtureIssue -Number 42 -Body $body
            Set-BoardMock -Blocked @($issue) -States @{ 2 = 'CLOSED' }

            $run = Invoke-ReadyTickets -Parameters @{ Repo = $repo; DryRun = $true }

            $run.ExitCode | Should -Be 0
            @($run.Output -match ('^#42 unblock \| ' + [regex]::Escape($issue.title) + ' \| depends on: #2 \(closed\)$')).Count | Should -Be 1
            $run.Output | Should -Contain 'summary: examined=1 unblock=1 still-blocked=0 unparseable=0'
        }

        It 'DryRun_DependsOnValueUnreadable_ReportsUnparseable' -Tag 'FR-021', 'FR-023' {
            $issue = New-FixtureIssue -Number 43 -Body "> **Depends on:** WSA-02 `u{00B7} **Blocks:** none`n"
            Set-BoardMock -Blocked @($issue) -States @{}

            $run = Invoke-ReadyTickets -Parameters @{ Repo = $repo; DryRun = $true }

            $run.ExitCode | Should -Be 0
            @($run.Output -match ('^#43 unparseable \| ' + [regex]::Escape($issue.title) + " \| Depends on value not readable: 'WSA-02'$")).Count | Should -Be 1
            $run.Output | Should -Contain 'summary: examined=1 unblock=0 still-blocked=0 unparseable=1'
        }

        It 'DryRun_TitleAndUnreadableValueHoldUrl_PrintsUrlPlaceholder' -Tag 'FR-023', 'FR-026' {
            $title = 'Fixture task tracked at https://example.test/board/44'
            $issue = New-FixtureIssue -Number 44 -Title $title -Body "> **Depends on:** see https://example.test/board/7 `u{00B7} **Blocks:** none`n"
            Set-BoardMock -Blocked @($issue) -States @{}

            $run = Invoke-ReadyTickets -Parameters @{ Repo = $repo; DryRun = $true }

            $run.ExitCode | Should -Be 0
            $run.Output | Should -Contain "#44 unparseable | Fixture task tracked at <url> | Depends on value not readable: 'see <url>'"
            @($run.Output -match 'https?://').Count | Should -Be 0
            $run.Output | Should -Contain 'summary: examined=1 unblock=0 still-blocked=0 unparseable=1'
        }
    }

    Context 'LiveRun' {
        BeforeEach {
            $global:WsaReadyTicketsEditLog = [System.Collections.Generic.List[string]]::new()
        }

        AfterEach {
            Remove-Variable -Name WsaReadyTicketsEditLog -Scope Global -ErrorAction SilentlyContinue
        }

        It 'LiveRun_NoDependsOnLine_ReportsUnparseableAndEditsNothing' -Tag 'US4-AC5' {
            $issue = New-FixtureIssue -Number 32 -Body "Fixture task body without a dependency line.`n"
            Set-BoardMock -Blocked @($issue) -States @{}

            $run = Invoke-ReadyTickets -Parameters @{ Repo = $repo }

            $run.ExitCode | Should -Be 0
            @($run.Output -match ('^#32 unparseable \| ' + [regex]::Escape($issue.title) + ' \| no Depends on line$')).Count | Should -Be 1
            $run.Output | Should -Contain 'summary: examined=1 unblock=0 still-blocked=0 unparseable=1'
            Should -Invoke gh -ParameterFilter { $args -contains 'edit' -and $args -contains '32' } -Times 0 -Exactly
        }

        It 'LiveRun_DependencyNotFound_ReportsStillBlockedAndEditsNothing' -Tag 'US4-AC6' {
            $issue = New-FixtureIssue -Number 33 -Body "> **Depends on:** #999 `u{00B7} **Blocks:** none`n"
            Set-BoardMock -Blocked @($issue) -States @{}

            $run = Invoke-ReadyTickets -Parameters @{ Repo = $repo }

            $run.ExitCode | Should -Be 0
            @($run.Output -match ('^#33 still blocked \| ' + [regex]::Escape($issue.title) + ' \| blocked by: #999 \(not found\)$')).Count | Should -Be 1
            Should -Invoke gh -ParameterFilter { $args -contains 'edit' } -Times 0 -Exactly
        }

        It 'LiveRun_OneReadyOneBlocked_SwapsLabelsOnReadyIssueOnly' -Tag 'US4-AC7' {
            $ready = New-FixtureIssue -Number 3 -Body "> **Depends on:** #2 `u{00B7} **Blocks:** #4, #6`n"
            $blocked = New-FixtureIssue -Number 4 -Body "> **Depends on:** #3 `u{00B7} **Blocks:** #5`n"
            Set-BoardMock -Blocked @($ready, $blocked) -States @{ 2 = 'CLOSED'; 3 = 'OPEN' }
            Mock gh { $global:WsaReadyTicketsEditLog.Add(($args -join ' ')); '' } -ParameterFilter { $args[0] -eq 'issue' -and $args[1] -eq 'edit' }

            $live = Invoke-ReadyTickets -Parameters @{ Repo = $repo }
            $dry = Invoke-ReadyTickets -Parameters @{ Repo = $repo; DryRun = $true }

            $live.ExitCode | Should -Be 0
            Should -Invoke gh -ParameterFilter { $args[1] -eq 'edit' -and $args[2] -eq '3' -and $args -contains '--add-label' -and $args -contains 'agent:ready' } -Times 1 -Exactly
            Should -Invoke gh -ParameterFilter { $args[1] -eq 'edit' -and $args[2] -eq '3' -and $args -contains '--remove-label' -and $args -contains 'status:blocked' } -Times 1 -Exactly
            Should -Invoke gh -ParameterFilter { $args[1] -eq 'edit' -and $args[2] -eq '4' } -Times 0 -Exactly
            $global:WsaReadyTicketsEditLog.Count | Should -Be 2
            $global:WsaReadyTicketsEditLog[0] | Should -Match '--add-label agent:ready'
            $global:WsaReadyTicketsEditLog[1] | Should -Match '--remove-label status:blocked'
            $live.Output | Should -Contain 'writes: applied=1 partial=0 failed=0 not-attempted=0'

            $dry.ExitCode | Should -Be 0
            $decisionLines = { param($lines) @($lines | Where-Object { $_ -notmatch '^ready-tickets mode=' -and $_ -notmatch '^writes?[ :]' }) }
            $liveDecisions = & $decisionLines $live.Output
            $dryDecisions = & $decisionLines $dry.Output
            $liveDecisions.Count | Should -BeGreaterThan 0
            ($liveDecisions -join "`n") | Should -BeExactly ($dryDecisions -join "`n")
        }

        It 'LiveRun_AfterSwapWithNoNewClosure_UnblocksNothing' -Tag 'US4-AC8' {
            $blocked = New-FixtureIssue -Number 4 -Body "> **Depends on:** #3 `u{00B7} **Blocks:** #5`n"
            Set-BoardMock -Blocked @($blocked) -States @{ 2 = 'CLOSED'; 3 = 'OPEN' }

            $run = Invoke-ReadyTickets -Parameters @{ Repo = $repo }

            $run.ExitCode | Should -Be 0
            $run.Output | Should -Contain 'summary: examined=1 unblock=0 still-blocked=1 unparseable=0'
            $run.Output | Should -Contain 'writes: applied=0 partial=0 failed=0 not-attempted=0'
            Should -Invoke gh -ParameterFilter { $args -contains 'edit' } -Times 0 -Exactly
        }

        It 'LiveRun_GhNotAuthenticated_FailsWithLoginHintAndEditsNothing' -Tag 'US4-AC9' {
            $issue = New-FixtureIssue -Number 3 -Body "> **Depends on:** #2 `u{00B7} **Blocks:** #4, #6`n"
            Set-BoardMock -Blocked @($issue) -States @{ 2 = 'CLOSED' } -AuthFails

            $run = Invoke-ReadyTickets -Parameters @{ Repo = $repo }

            $run.ExitCode | Should -Be 2
            ($run.Errors -join "`n") | Should -Match 'gh auth login'
            Should -Invoke gh -Times 1 -Exactly
            Should -Invoke gh -ParameterFilter { $args[0] -ne 'auth' } -Times 0 -Exactly
        }

        It 'LiveRun_RemoveLabelFailsOnFirstReadyIssue_ReportsPartialAndStops' -Tag 'T-W1', 'FR-024', 'FR-025' {
            $first = New-FixtureIssue -Number 3 -Body "> **Depends on:** #2 `u{00B7} **Blocks:** none`n"
            $second = New-FixtureIssue -Number 5 -Body "> **Depends on:** #2 `u{00B7} **Blocks:** none`n"
            Set-BoardMock -Blocked @($first, $second) -States @{ 2 = 'CLOSED' }
            Mock gh { $global:LASTEXITCODE = 1; 'HTTP 403: fixture write refused' } -ParameterFilter { $args[1] -eq 'edit' -and $args[2] -eq '3' -and $args -contains '--remove-label' }

            $run = Invoke-ReadyTickets -Parameters @{ Repo = $repo }

            $run.ExitCode | Should -Be 3
            @($run.Output -match '^write #3 partial \| agent:ready added, status:blocked NOT removed: .*fixture write refused').Count | Should -Be 1
            $run.Output | Should -Contain 'write #5 not attempted'
            $run.Output | Should -Contain 'writes: applied=0 partial=1 failed=0 not-attempted=1'
            $errors = $run.Errors -join "`n"
            $errors | Should -Match '#3'
            $errors | Should -Match 'remove-label'
            $errors | Should -Match 'fixture write refused'
            $errors | Should -Match 're-run to converge'
            Should -Invoke gh -ParameterFilter { $args[1] -eq 'edit' -and $args[2] -eq '5' } -Times 0 -Exactly
        }

        It 'LiveRun_AddLabelFails_ReportsFailedAndSkipsRemove' -Tag 'T-W2', 'FR-024' {
            $first = New-FixtureIssue -Number 3 -Body "> **Depends on:** #2 `u{00B7} **Blocks:** none`n"
            $second = New-FixtureIssue -Number 5 -Body "> **Depends on:** none`n"
            Set-BoardMock -Blocked @($first, $second) -States @{ 2 = 'CLOSED' }
            Mock gh { $global:LASTEXITCODE = 1; 'HTTP 403: fixture write refused' } -ParameterFilter { $args[1] -eq 'edit' -and $args[2] -eq '3' -and $args -contains '--add-label' }

            $run = Invoke-ReadyTickets -Parameters @{ Repo = $repo }

            $run.ExitCode | Should -Be 3
            @($run.Output -match '^write #3 failed \| agent:ready NOT added: .*fixture write refused').Count | Should -Be 1
            $run.Output | Should -Contain 'write #5 not attempted'
            $run.Output | Should -Contain 'writes: applied=0 partial=0 failed=1 not-attempted=1'
            ($run.Errors -join "`n") | Should -Match 're-run to converge'
            Should -Invoke gh -ParameterFilter { $args[1] -eq 'edit' -and $args[2] -eq '3' -and $args -contains '--remove-label' } -Times 0 -Exactly
            Should -Invoke gh -ParameterFilter { $args[1] -eq 'edit' -and $args[2] -eq '5' } -Times 0 -Exactly
        }

        It 'LiveRun_IssueHoldsBothLabels_ConvergesToAgentReady' -Tag 'T-W3', 'FR-024' {
            # A previous partial run left #3 with agent:ready and status:blocked; G2 lists it again.
            $issue = New-FixtureIssue -Number 3 -Body "> **Depends on:** #2 `u{00B7} **Blocks:** none`n"
            Set-BoardMock -Blocked @($issue) -States @{ 2 = 'CLOSED' }

            $run = Invoke-ReadyTickets -Parameters @{ Repo = $repo }

            $run.ExitCode | Should -Be 0
            Should -Invoke gh -ParameterFilter { $args[1] -eq 'edit' -and $args[2] -eq '3' -and $args -contains '--add-label' } -Times 1 -Exactly
            Should -Invoke gh -ParameterFilter { $args[1] -eq 'edit' -and $args[2] -eq '3' -and $args -contains '--remove-label' } -Times 1 -Exactly
            @($run.Output -match '^write #3 applied \| agent:ready added, status:blocked removed$').Count | Should -Be 1
            $run.Output | Should -Contain 'writes: applied=1 partial=0 failed=0 not-attempted=0'
        }

        It 'LiveRun_AgentReadyLabelMissing_FailsWithoutEdits' -Tag 'T-W4', 'FR-025' {
            $issue = New-FixtureIssue -Number 3 -Body "> **Depends on:** #2 `u{00B7} **Blocks:** none`n"
            Set-BoardMock -Blocked @($issue) -States @{ 2 = 'CLOSED' } -Labels @()

            $run = Invoke-ReadyTickets -Parameters @{ Repo = $repo }

            $run.ExitCode | Should -Be 2
            $errors = $run.Errors -join "`n"
            $errors | Should -Match 'agent:ready'
            $errors | Should -Match 'create the label'
            Should -Invoke gh -ParameterFilter { $args -contains 'edit' } -Times 0 -Exactly
        }
    }

    Context 'Arguments' {
        It 'Repo_Malformed_FailsWithoutGhCalls' -Tag 'T-R2a', 'FR-021' {
            $run = Invoke-ReadyTickets -Parameters @{ Repo = 'bad'; DryRun = $true }

            $run.ExitCode | Should -Be 1
            $errors = $run.Errors -join "`n"
            $errors | Should -Match '-Repo'
            $errors | Should -Match 'owner/repo'
            Should -Invoke gh -Times 0 -Exactly
        }

        It 'Repo_Omitted_FailsWithoutPromptOrGhCalls' -Tag 'T-R2b', 'FR-021' {
            $run = Invoke-ReadyTickets -Parameters @{ DryRun = $true }

            $run.ExitCode | Should -Be 1
            $errors = $run.Errors -join "`n"
            $errors | Should -Match '-Repo'
            $errors | Should -Match 'owner/repo'
            Should -Invoke gh -Times 0 -Exactly
        }
    }
}
