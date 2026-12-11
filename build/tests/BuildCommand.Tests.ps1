#Requires -Version 7.2

BeforeAll {
    $script:RepoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..' '..')).Path
    $script:BuildScript = Join-Path $script:RepoRoot 'build' 'build.ps1'
    $script:ComponentFile = Join-Path $script:RepoRoot 'build' 'required-components.json'

    function Invoke-BuildScript {
        param([string[]]$Arguments)
        $output = & pwsh -NoProfile -File $script:BuildScript @Arguments 2>&1
        [pscustomobject]@{
            ExitCode = $LASTEXITCODE
            Output   = (($output | ForEach-Object { "$_" }) -join [Environment]::NewLine)
        }
    }
}

Describe 'Build command' {
    It 'Preflight_MissingComponent_NamesComponentAndExitsWithCode2' -Tag 'US1', 'US1-AC5', 'FR-010' {
        # A fake vswhere that finds nothing simulates a machine without any required component.
        $fake = Join-Path $TestDrive 'fake-vswhere.cmd'
        Set-Content -LiteralPath $fake -Value '@exit /b 0' -Encoding ascii

        $components = (Get-Content -LiteralPath $script:ComponentFile -Raw | ConvertFrom-Json).components
        $first = $components[0]

        $result = Invoke-BuildScript -Arguments @('-Configuration', 'Debug', '-VsWherePath', $fake)

        $result.ExitCode | Should -Be 2 -Because 'a missing component exits with code 2'
        $result.Output | Should -Match ([regex]::Escape("Missing Visual Studio component: $($first.id)")) -Because 'the message names the component'
        $result.Output | Should -Match 'docs/build\.md'
    }

    It 'Build_InvalidConfigurationOrPlatformParameter_IsRejected' -Tag 'Guard', 'FR-008' {
        $command = Get-Command -Name $script:BuildScript
        $command.Parameters.Keys | Should -Not -Contain 'Platform' -Because 'the script always builds x86'

        $validate = $command.Parameters['Configuration'].Attributes | Where-Object { $_ -is [System.Management.Automation.ValidateSetAttribute] }
        @($validate.ValidValues | Sort-Object) | Should -Be @('Debug', 'Release')

        $badConfiguration = Invoke-BuildScript -Arguments @('-Configuration', 'Debug64')
        $badConfiguration.ExitCode | Should -Not -Be 0
        $badConfiguration.Output | Should -Match 'Debug64'

        $badPlatform = Invoke-BuildScript -Arguments @('-Configuration', 'Debug', '-Platform', 'x64')
        $badPlatform.ExitCode | Should -Not -Be 0
        $badPlatform.Output | Should -Match 'Platform'
    }
}
