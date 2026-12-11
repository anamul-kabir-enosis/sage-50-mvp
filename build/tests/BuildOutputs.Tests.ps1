#Requires -Version 7.2

BeforeAll {
    $script:RepoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..' '..')).Path
    $script:BuildScript = Join-Path $script:RepoRoot 'build' 'build.ps1'
    $script:OutputScript = Join-Path $script:RepoRoot 'build' 'Test-BuildOutputs.ps1'
}

Describe 'Build outputs' {
    It 'ManagedAssembliesAndExes_Inspected_AllReportX86MachineType' -Tag 'US2', 'US2-AC5', 'Slow' {
        & pwsh -NoProfile -File $script:BuildScript -Configuration Release *> $null
        $LASTEXITCODE | Should -Be 0 -Because 'the Release build command must succeed before the outputs are inspected'

        $binaries = @(& $script:OutputScript -Configuration Release 3>$null)
        $managed = @($binaries | Where-Object { $_.Kind -in @('Managed', 'Mixed') })

        # Launcher, Contracts, Core, Data, ComServices, UI and the mixed-mode Bridge
        $managed.Count | Should -BeGreaterOrEqual 7 -Because 'every managed EXE, DLL and the bridge must be inspected'
        @($managed | Where-Object { $_.Machine -ne 'x86' }).Count | Should -Be 0 -Because 'every managed binary must report the x86 machine type'
    }
}

Describe 'Binary inspection' {
    BeforeAll {
        foreach ($config in 'Debug', 'Release') {
            & pwsh -NoProfile -File $script:BuildScript -Configuration $config *> $null
            if ($LASTEXITCODE -ne 0) { throw "The $config build command failed before inspection." }
        }
        $script:ReleaseBinaries = @(& $script:OutputScript -Configuration Release 3>$null)
        $script:DebugBinaries = @(& $script:OutputScript -Configuration Debug 3>$null)
    }

    It 'ReleaseNativeDlls_Inspected_AllReportX86MachineType' -Tag 'US2', 'US2-AC2', 'Slow' {
        $native = @($script:ReleaseBinaries | Where-Object { $_.Kind -eq 'Native' })
        foreach ($name in 'Workshop.Posting.dll', 'Workshop.Shell.dll', 'Workshop.Tasks.dll') {
            $native.Name | Should -Contain $name -Because "$name must be inspected as a native DLL"
        }
        @($native | Where-Object { $_.Machine -ne 'x86' }).Count | Should -Be 0 -Because 'every native DLL must report the x86 machine type (0x14C)'
    }

    It 'ReleaseLauncherAndBridge_Inspected_LauncherRequires32BitAndBridgeIsX86MixedMode' -Tag 'US2', 'US2-AC3', 'Slow' {
        $launcher = @($script:ReleaseBinaries | Where-Object { $_.Name -eq 'Workshop.Launcher.exe' })
        $launcher.Count | Should -Be 1 -Because 'the launcher must be inspected'
        $launcher[0].Kind | Should -Be 'Managed'
        $launcher[0].Machine | Should -Be 'x86'
        $launcher[0].Requires32Bit | Should -BeTrue -Because 'the launcher carries the CLR 32-bit-required flag'

        $bridge = @($script:ReleaseBinaries | Where-Object { $_.Name -eq 'Workshop.Bridge.dll' })
        $bridge.Count | Should -Be 1 -Because 'the bridge must be inspected'
        $bridge[0].Kind | Should -Be 'Mixed' -Because 'the bridge is a mixed-mode C++/CLI DLL'
        $bridge[0].Machine | Should -Be 'x86'
    }

    It 'BothConfigurations_Listed_EveryExeAndDllHasPdbExceptHeaderOnlyCommon' -Tag 'US2', 'US2-AC4', 'Slow' {
        foreach ($set in @{ Name = 'Debug'; Items = $script:DebugBinaries }, @{ Name = 'Release'; Items = $script:ReleaseBinaries }) {
            $set.Items.Count | Should -BeGreaterThan 0 -Because "the $($set.Name) outputs must be inspected"
            @($set.Items | Where-Object { -not $_.HasPdb } | ForEach-Object Name) | Should -BeNullOrEmpty -Because "every $($set.Name) EXE and DLL has a PDB"
            $set.Items.Name | Should -Not -Contain 'Workshop.Common.dll' -Because 'Workshop.Common is header-only and produces no binary'
        }
    }

    It 'ShellDll_ExportTableRead_ReleaseHasNoTestHostDebugHasIt' -Tag 'US5', 'FR-018', 'Slow' {
        $release = @($script:ReleaseBinaries | Where-Object { $_.Name -eq 'Workshop.Shell.dll' })
        $debug = @($script:DebugBinaries | Where-Object { $_.Name -eq 'Workshop.Shell.dll' })
        $release.Count | Should -Be 1 -Because 'the Release shell must be inspected'
        $debug.Count | Should -Be 1 -Because 'the Debug shell must be inspected'
        $release[0].Exports | Should -Not -Contain 'WsShell_TestHost' -Because 'the test host entry is Debug-only (contracts/shell-test-host.md)'
        $debug[0].Exports | Should -Contain 'WsShell_TestHost' -Because 'the Debug shell exports the FlaUI test host entry'
    }
}

Describe 'Clean builds' {
    BeforeAll {
        function Get-OutputSet {
            param([string]$Configuration)
            $dir = Join-Path $script:RepoRoot 'out' $Configuration
            @(Get-ChildItem -LiteralPath $dir -File | Where-Object { $_.Extension -in '.exe', '.dll', '.lib' } | ForEach-Object Name | Sort-Object)
        }
        $script:Expected = @('Workshop.Launcher.exe', 'Workshop.Contracts.dll', 'Workshop.Core.dll', 'Workshop.Data.dll', 'Workshop.ComServices.dll',
            'Workshop.UI.dll', 'Workshop.Bridge.dll', 'Workshop.NativeData.lib', 'Workshop.Posting.dll', 'Workshop.Shell.dll', 'Workshop.Tasks.dll',
            'Workshop.Core.Tests.dll', 'Workshop.Data.Tests.dll', 'Workshop.Acceptance.dll', 'Workshop.Native.Tests.dll')
    }

    It 'Build_DebugClean_ProducesLauncherAndEveryProjectBinaryWithNoManagedWarnings' -Tag 'US1', 'US1-AC1', 'Slow' {
        $output = & pwsh -NoProfile -File $script:BuildScript -Configuration Debug -Clean 2>&1 | ForEach-Object { "$_" }
        $LASTEXITCODE | Should -Be 0 -Because ($output -join "`n")
        $set = Get-OutputSet -Configuration Debug
        foreach ($name in $script:Expected) { $set | Should -Contain $name }
        ($output -join "`n") | Should -Not -Match '\.csproj.*warning CS' -Because 'managed projects build without warnings'
    }

    It 'Build_ReleaseClean_ProducesLauncherAndEveryProjectBinary' -Tag 'US1', 'US1-AC2', 'Slow' {
        & pwsh -NoProfile -File $script:BuildScript -Configuration Release -Clean *> $null
        $LASTEXITCODE | Should -Be 0
        $set = Get-OutputSet -Configuration Release
        foreach ($name in $script:Expected) { $set | Should -Contain $name }
    }

    It 'Build_RepeatedWithoutClean_SucceedsWithSameOutputSet' -Tag 'US1', 'US1-AC8', 'Slow' {
        & pwsh -NoProfile -File $script:BuildScript -Configuration Debug *> $null
        $LASTEXITCODE | Should -Be 0
        $first = Get-OutputSet -Configuration Debug
        & pwsh -NoProfile -File $script:BuildScript -Configuration Debug *> $null
        $LASTEXITCODE | Should -Be 0
        (Get-OutputSet -Configuration Debug) -join ',' | Should -Be ($first -join ',')
    }

    It 'Build_Completed_WritesEveryBinaryAndLibToOutConfiguration' -Tag 'US1', 'FR-004', 'Slow' {
        & pwsh -NoProfile -File $script:BuildScript -Configuration Debug *> $null
        $LASTEXITCODE | Should -Be 0
        foreach ($name in $script:Expected) {
            Test-Path -LiteralPath (Join-Path $script:RepoRoot 'out' 'Debug' $name) | Should -BeTrue -Because "$name goes to out/Debug"
        }
        Get-ChildItem -Path (Join-Path $script:RepoRoot 'src'), (Join-Path $script:RepoRoot 'tests') -Recurse -Include *.dll, *.exe -File -ErrorAction SilentlyContinue |
            Where-Object { $_.FullName -notmatch '\\(obj|packages)\\' } | Should -BeNullOrEmpty -Because 'no binary lands beside the sources'
    }
}

Describe 'Launcher run' {
    It 'ReleaseLauncher_Run_ExitsZeroWithEmptyStderr' -Tag 'US3', 'US3-AC1', 'FR-018', 'Slow' {
        & pwsh -NoProfile -File $script:BuildScript -Configuration Release *> $null
        $LASTEXITCODE | Should -Be 0 -Because 'the Release build command must succeed before the launcher is run'

        $result = @(& $script:OutputScript -Configuration Release -RunLauncher 3>$null | Where-Object { $_.PSObject.Properties.Name -contains 'ExitCode' })
        $result.Count | Should -Be 1 -Because '-RunLauncher emits one run result'
        $result[0].ExitCode | Should -Be 0 -Because 'the launcher exits 0'
        $result[0].StdErr | Should -BeNullOrEmpty -Because 'the launcher writes nothing to stderr'
    }
}
