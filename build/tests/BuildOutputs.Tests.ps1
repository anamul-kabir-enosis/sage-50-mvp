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
