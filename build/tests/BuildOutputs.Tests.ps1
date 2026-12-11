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
