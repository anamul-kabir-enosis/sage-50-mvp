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
    }

    Context 'LiveRun' {
    }

    Context 'Arguments' {
    }
}
