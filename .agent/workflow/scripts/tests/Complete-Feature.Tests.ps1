#Requires -Version 7.2
# Run: Invoke-Pester .agent/workflow/scripts/tests
# Runs Complete-Feature.ps1 -Push against a local bare origin and a stubbed gh: nothing leaves this machine.
BeforeAll {
    Import-Module (Join-Path $PSScriptRoot '../WorkflowLib.psm1') -Force
    $script:CompleteFeature = (Resolve-Path (Join-Path $PSScriptRoot '../Complete-Feature.ps1')).Path
    $script:PrUrl = 'https://github.com/example/repo/pull/50'

    # A child process, so that a hang fails the test instead of blocking the run.
    function Invoke-Child([string[]]$Arguments, [string]$StubDir, [int]$TimeoutSeconds = 60) {
        $psi = [System.Diagnostics.ProcessStartInfo]::new((Get-Process -Id $PID).Path)
        foreach ($a in @('-NoProfile', '-NonInteractive') + $Arguments) { $psi.ArgumentList.Add($a) }
        $psi.RedirectStandardOutput = $true
        $psi.RedirectStandardError = $true
        $psi.Environment['PATH'] = $StubDir + [System.IO.Path]::PathSeparator + $env:PATH
        $psi.Environment['GH_TOKEN'] = 'stub-no-network'
        $psi.Environment['GH_CONFIG_DIR'] = $StubDir
        $p = [System.Diagnostics.Process]::Start($psi)
        $out = $p.StandardOutput.ReadToEndAsync()
        $err = $p.StandardError.ReadToEndAsync()
        if (-not $p.WaitForExit($TimeoutSeconds * 1000)) {
            $p.Kill($true)
            throw "timed out after $TimeoutSeconds s"
        }
        return [pscustomobject]@{ ExitCode = $p.ExitCode; StdOut = $out.Result; StdErr = $err.Result }
    }

    # A feature that passes every release gate, plus a gh.cmd stub with the given body.
    function New-ReleaseFixture([string[]]$GhBody) {
        $root = Join-Path ([System.IO.Path]::GetTempPath()) ("wsa-rel-" + [guid]::NewGuid().ToString('N').Substring(0, 8))
        $origin = Join-Path $root 'origin.git'; $repo = Join-Path $root 'repo'
        $fd = Join-Path $root 'feature'; $stub = Join-Path $root 'stub'
        New-Item -ItemType Directory -Path $fd, $stub -Force | Out-Null

        git init --bare -q -b developemnt $origin
        git clone -q $origin $repo 2>$null
        git -C $repo config user.email t@example.invalid; git -C $repo config user.name t
        Set-Content (Join-Path $repo 'README.md') 'r'; git -C $repo add README.md; git -C $repo commit -q -m init
        git -C $repo push -q origin developemnt 2>$null
        git -C $repo checkout -q -b wsa-99-release
        New-Item -ItemType Directory (Join-Path $repo 'src/item') -Force | Out-Null
        Set-Content (Join-Path $repo 'src/item/a.txt') 'x'; git -C $repo add .; git -C $repo commit -q -m 'WSA-99 - item'

        Write-WfJson ([ordered]@{
                ticket_key = 'WSA-99'; title = 'Release'; issue_number = 99; branch = 'wsa-99-release'
                base_branch = 'developemnt'; worktree = ($repo -replace '\\', '/'); owned_paths = @('src/item/**')
                ui_surface = $false; human_gates = [ordered]@{ merge_ready = 'off'; ux_acceptance = 'off' }
            }) (Join-Path $fd 'workflow.json')
        Copy-Item (Join-Path $PSScriptRoot '../../templates/workflow-state.initial.json') (Join-Path $fd 'workflow-state.json')
        Set-WfGateStatus -FeatureDir $fd -Gate tech_lead_review -Status merge_ready | Out-Null
        $state = Read-WfJson (Join-Path $fd 'workflow-state.json')
        $state.test_session.final_verify = [ordered]@{ status = 'pass'; commit = (git -C $repo rev-parse HEAD).Trim(); command = 'x'; impact = 'build-only' }
        Write-WfJson $state (Join-Path $fd 'workflow-state.json')
        Set-Content (Join-Path $fd 'pr-body.md') 'Closes #99'
        Set-Content (Join-Path $stub 'gh.cmd') (@('@echo off') + $GhBody)

        $resolved = (Invoke-Child @('-Command', '(Get-Command gh).Source') $stub).StdOut.Trim()
        if ($resolved -ne (Join-Path $stub 'gh.cmd')) { throw "gh resolves to '$resolved', not to the stub" }
        return [pscustomobject]@{ Root = $root; FeatureDir = $fd; Stub = $stub }
    }

    function Invoke-Release($Fixture) {
        Invoke-Child @('-File', $script:CompleteFeature, '-FeatureDir', $Fixture.FeatureDir, '-Push') $Fixture.Stub
    }
}

Describe 'Complete-Feature -Push' {
    AfterEach { Remove-Item $fixture.Root -Recurse -Force -ErrorAction SilentlyContinue }

    It 'reports the URL from gh stdout as a string when gh also writes to stderr' {
        # The pause makes the last stderr line arrive after the URL.
        $fixture = New-ReleaseFixture @(
            'if "%1"=="issue" exit /b 0'
            'echo Warning: 1 uncommitted change 1>&2'
            "echo $PrUrl"
            'ping -n 2 127.0.0.1 >nul'
            'echo Creating pull request 1>&2'
            'exit /b 0'
        )
        $r = Invoke-Release $fixture

        $r.ExitCode | Should -Be 0 -Because "$($r.StdOut)$($r.StdErr)"
        $r.StdOut | Should -Not -Match 'JSON is truncated'
        $json = $r.StdOut.Substring($r.StdOut.IndexOf('{')) | ConvertFrom-Json -AsHashtable
        $json.pushed | Should -BeTrue
        $json.pr_url | Should -BeOfType [string]
        $json.pr_url | Should -Be $PrUrl
    }

    It 'keeps gh stderr in the error when pr create fails' {
        $fixture = New-ReleaseFixture @(
            'echo a pull request already exists 1>&2'
            'exit /b 1'
        )
        $r = Invoke-Release $fixture

        $r.ExitCode | Should -Not -Be 0
        "$($r.StdOut)$($r.StdErr)" | Should -Match 'a pull request already exists'
    }
}
