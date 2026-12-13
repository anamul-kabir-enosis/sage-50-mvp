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

Describe 'Build command with real builds' {
    BeforeAll {
        $script:ExcludeRedNative = 'FullyQualifiedName!~StubCommandTests&FullyQualifiedName!~SessionCoordinatorTests&FullyQualifiedName!~ResourceIdTests'
    }

    It 'Build_TestSwitch_RunsUnitTestsAndExcludesIntegration' -Tag 'US1', 'US1-AC3', 'Slow' {
        $result = Invoke-BuildScript -Arguments @('-Configuration', 'Debug', '-Test', '-Filter', $script:ExcludeRedNative)
        $result.ExitCode | Should -Be 0 -Because $result.Output
        $result.Output | Should -Match 'TestCaseFilter: .*TestCategory!=Integration'
        $result.Output | Should -Not -Match 'Integration category: included'
    }

    It 'Build_IntegrationSwitch_LogsIntegrationCategoryIncludedAndZeroTestsPass' -Tag 'US1', 'US1-AC4', 'Slow' {
        $result = Invoke-BuildScript -Arguments @('-Configuration', 'Debug', '-Test', '-Integration', '-Filter', 'TestCategory=Integration')
        $result.ExitCode | Should -Be 0 -Because $result.Output
        $result.Output | Should -Match 'Integration category: included'
    }

    It 'Build_TestSwitchWithFailingTest_ExitsNonZero' -Tag 'US1', 'US1-AC7', 'Slow' {
        . (Join-Path $script:RepoRoot 'build' 'BuildCommon.ps1')
        $tooling = Find-VsToolingPath
        $dir = Join-Path $TestDrive 'failing'
        New-Item -ItemType Directory -Path $dir | Out-Null
        $versions = Join-Path $script:RepoRoot 'build' 'versions.props'
        Set-Content -LiteralPath (Join-Path $dir 'Failing.Tests.csproj') -Value @"
<Project Sdk="Microsoft.NET.Sdk">
  <Import Project="$versions" />
  <PropertyGroup>
    <TargetFramework>net48</TargetFramework>
    <PlatformTarget>x86</PlatformTarget>
    <OutputType>Library</OutputType>
    <OutDir>$dir\out\</OutDir>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="NUnit" Version="`$(NUnitVersion)" />
    <PackageReference Include="NUnit3TestAdapter" Version="`$(NUnit3TestAdapterVersion)" />
    <PackageReference Include="Microsoft.NET.Test.Sdk" Version="`$(MicrosoftNETTestSdkVersion)" />
  </ItemGroup>
</Project>
"@
        Set-Content -LiteralPath (Join-Path $dir 'T.cs') -Value 'using NUnit.Framework; public class T { [Test] public void Fails() { Assert.Fail("deliberate"); } }'
        & $tooling.MSBuild (Join-Path $dir 'Failing.Tests.csproj') /restore /nologo /v:q 2>&1 | Out-Null
        $LASTEXITCODE | Should -Be 0 -Because 'the fixture project must build'
        $code = Invoke-VstestRun -TestAssemblies @(Join-Path $dir 'out\Failing.Tests.dll') -VsTestPath $tooling.VsTest 6>$null
        $code | Should -Not -Be 0
    }

    It 'Restore_LockedModeCleanTree_Succeeds' -Tag 'US1', 'FR-007', 'Slow' {
        $env:CI = 'true'
        try {
            $result = Invoke-BuildScript -Arguments @('-Configuration', 'Debug')
        }
        finally { Remove-Item Env:CI -ErrorAction SilentlyContinue }
        $result.Output | Should -Not -Match 'NU1004'
        $result.ExitCode | Should -Be 0 -Because $result.Output
    }
}

Describe 'Lock file drift' {
    BeforeAll {
        . (Join-Path $script:RepoRoot 'build' 'BuildCommon.ps1')
    }

    It 'Restore_LockFileDrift_FailsNamingTheOutOfDateLockFile' -Tag 'US4', 'US4-AC2', 'FR-007' {
        $lock = 'C:\work\src\managed\Workshop.Core\packages.lock.json'
        $text = @(
            'Restoring packages for C:\work\src\managed\Workshop.Core\Workshop.Core.csproj...'
            "C:\work\src\managed\Workshop.Core\Workshop.Core.csproj : error NU1004: The packages lock file is inconsistent with the project dependencies so not all packages can be installed. Run a NuGet restore with RestoreLockedMode=false to update the lock file. [$lock]"
        ) -join [Environment]::NewLine

        $message = ConvertTo-LockFileDriftMessage -RestoreOutput $text

        $message | Should -Match ([regex]::Escape($lock)) -Because 'the message names the out-of-date lock file'
        $message | Should -Match 'out of date' -Because 'the message says what is wrong'
    }

    It 'Restore_NoDrift_ReturnsNoMessage' -Tag 'US4', 'US4-AC2', 'FR-007' {
        ConvertTo-LockFileDriftMessage -RestoreOutput 'Restored C:\work\x.csproj (in 1 sec).' | Should -BeNullOrEmpty
    }
}

Describe 'Debug runtime for test runs' {
    BeforeAll {
        . (Join-Path $script:RepoRoot 'build' 'BuildCommon.ps1')
    }

    It 'DebugRuntime_RedistFolders_AreOnlyTheX86V142DebugCrtAndMfc' -Tag 'Guard' {
        $vs = Join-Path $TestDrive 'vs'
        $msvc = Join-Path $vs 'VC\Redist\MSVC'
        $wanted = @(
            Join-Path $msvc '14.29.30133\debug_nonredist\x86\Microsoft.VC142.DebugCRT'
            Join-Path $msvc '14.29.30133\debug_nonredist\x86\Microsoft.VC142.DebugMFC'
        )
        $others = @(
            Join-Path $msvc '14.29.30133\debug_nonredist\x64\Microsoft.VC142.DebugCRT'
            Join-Path $msvc '14.29.30133\onecore\debug_nonredist\x86\Microsoft.VC142.DebugCRT'
            Join-Path $msvc '14.40.33807\debug_nonredist\x86\Microsoft.VC143.DebugCRT'
        )
        New-Item -ItemType Directory -Path ($wanted + $others) -Force | Out-Null
        $fake = Join-Path $TestDrive 'redist-vswhere.cmd'
        Set-Content -LiteralPath $fake -Value "@echo $vs" -Encoding ascii

        $found = @(Get-DebugRuntimeDirectories -VsWherePath $fake)

        @($found | Sort-Object) | Should -Be @($wanted | Sort-Object)
    }

    It 'TestRun_RuntimeDirectories_AreOnPathForVstestAndRemovedAfterwards' -Tag 'Guard' {
        $seen = Join-Path $TestDrive 'seen-path.txt'
        $fake = Join-Path $TestDrive 'fake-vstest.ps1'
        Set-Content -LiteralPath $fake -Value "Set-Content -LiteralPath '$seen' -Value `$env:PATH; exit 0"
        $runtime = Join-Path $TestDrive 'runtime'
        $before = $env:PATH

        $code = Invoke-VstestRun -TestAssemblies (Join-Path $TestDrive 'a.Tests.dll') -VsTestPath $fake -RuntimeDirectories $runtime 6>$null

        $code | Should -Be 0
        (Get-Content -LiteralPath $seen -Raw).Trim() | Should -Be "$runtime;$before"
        $env:PATH | Should -BeExactly $before -Because 'the run must not leave PATH changed'
    }
}
