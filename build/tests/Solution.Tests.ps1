#Requires -Version 7.2

BeforeAll {
    $script:RepoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..' '..')).Path
    $script:SolutionPath = Join-Path $script:RepoRoot 'Workshop.sln'

    # contracts/project-graph.md: project name -> referenced project names
    $script:ContractGraph = [ordered]@{
        'Workshop.Launcher'      = @('Workshop.Bridge')
        'Workshop.Contracts'     = @()
        'Workshop.Core'          = @('Workshop.Contracts')
        'Workshop.Data'          = @('Workshop.Contracts', 'Workshop.Core')
        'Workshop.ComServices'   = @('Workshop.Contracts')
        'Workshop.UI'            = @('Workshop.Contracts', 'Workshop.Core')
        'Workshop.Bridge'        = @('Workshop.Contracts', 'Workshop.Core', 'Workshop.Data', 'Workshop.ComServices', 'Workshop.UI', 'Workshop.Common')
        'Workshop.Common'        = @()
        'Workshop.NativeData'    = @('Workshop.Common')
        'Workshop.Posting'       = @('Workshop.Common', 'Workshop.NativeData')
        'Workshop.Shell'         = @('Workshop.Common', 'Workshop.NativeData', 'Workshop.Tasks', 'Workshop.Bridge')
        'Workshop.Tasks'         = @('Workshop.Common', 'Workshop.NativeData', 'Workshop.Posting')
        'Workshop.Core.Tests'    = @('Workshop.Core', 'Workshop.Contracts')
        'Workshop.Data.Tests'    = @('Workshop.Data', 'Workshop.Core', 'Workshop.Contracts')
        'Workshop.Acceptance'    = @('Workshop.Shell', 'Workshop.Launcher')
        'Workshop.Native.Tests'  = @('Workshop.Common', 'Workshop.NativeData', 'Workshop.Posting', 'Workshop.Shell', 'Workshop.Tasks', 'Workshop.Bridge')
    }

    function Get-SolutionProjects {
        $pattern = '^Project\("\{(?<type>[^}]+)\}"\) = "(?<name>[^"]+)", "(?<path>[^"]+)", "\{(?<guid>[^}]+)\}"'
        foreach ($line in Get-Content -LiteralPath $script:SolutionPath) {
            $m = [regex]::Match($line, $pattern)
            if ($m.Success) {
                [pscustomobject]@{
                    Name = $m.Groups['name'].Value
                    Path = Join-Path $script:RepoRoot ($m.Groups['path'].Value -replace '\\', [System.IO.Path]::DirectorySeparatorChar)
                }
            }
        }
    }

    function Get-ProjectReferenceNames {
        param([string]$ProjectPath)
        $xml = [xml](Get-Content -LiteralPath $ProjectPath -Raw)
        $names = foreach ($node in $xml.SelectNodes("//*[local-name()='ProjectReference']")) {
            [System.IO.Path]::GetFileNameWithoutExtension(($node.GetAttribute('Include') -replace '\\', '/'))
        }
        @($names)
    }
}

Describe 'Solution structure' {
    It 'Solution_Loaded_ContainsExactly16ProjectsWithTheContractReferences' -Tag 'Guard', 'FR-001' {
        Test-Path -LiteralPath $script:SolutionPath | Should -BeTrue -Because 'Workshop.sln must exist at the repository root'

        $projects = @(Get-SolutionProjects)
        $projects.Count | Should -Be 16 -Because 'FR-001 fixes the project count'
        @($projects.Name | Sort-Object) | Should -Be @($script:ContractGraph.Keys | Sort-Object)

        foreach ($project in $projects) {
            Test-Path -LiteralPath $project.Path | Should -BeTrue -Because "$($project.Name) is listed in the solution"
            $actual = @(Get-ProjectReferenceNames -ProjectPath $project.Path | Sort-Object)
            $expected = @($script:ContractGraph[$project.Name] | Sort-Object)
            ($actual -join ',') | Should -Be ($expected -join ',') -Because "$($project.Name) must reference exactly the projects in contracts/project-graph.md"
        }

        # no cycles: repeatedly strip projects whose references are all stripped
        $remaining = @{}
        foreach ($key in $script:ContractGraph.Keys) { $remaining[$key] = @($script:ContractGraph[$key]) }
        do {
            $leaves = @($remaining.Keys | Where-Object { @($remaining[$_] | Where-Object { $remaining.ContainsKey($_) }).Count -eq 0 })
            foreach ($leaf in $leaves) { $remaining.Remove($leaf) }
        } while ($leaves.Count -gt 0 -and $remaining.Count -gt 0)
        $remaining.Count | Should -Be 0 -Because 'the project reference graph must be acyclic'
    }

    It 'Projects_Inspected_UseV142Net48AndMsBuildOnly' -Tag 'Guard', 'FR-003' {
        $projects = @(Get-SolutionProjects)
        $projects.Count | Should -BeGreaterThan 0

        foreach ($project in $projects) {
            $text = Get-Content -LiteralPath $project.Path -Raw
            switch ([System.IO.Path]::GetExtension($project.Path)) {
                '.vcxproj' {
                    $toolsets = [regex]::Matches($text, '<PlatformToolset>([^<]+)</PlatformToolset>') | ForEach-Object { $_.Groups[1].Value }
                    @($toolsets).Count | Should -BeGreaterThan 0 -Because "$($project.Name) must set a PlatformToolset"
                    @($toolsets | Where-Object { $_ -ne 'v142' }).Count | Should -Be 0 -Because "$($project.Name) must use only the v142 toolset"
                }
                '.csproj' {
                    $text | Should -Match '<TargetFramework>net48</TargetFramework>' -Because "$($project.Name) must target net48"
                    $text | Should -Match 'Project Sdk="Microsoft.NET.Sdk"' -Because "$($project.Name) is an SDK-style project built by MSBuild"
                }
            }
        }
    }

    It 'Solution_Opened_OffersOnlyDebugAndReleaseX86WithWin32AndX86Mappings' -Tag 'US2', 'US2-AC1', 'FR-002' {
        $lines = Get-Content -LiteralPath $script:SolutionPath
        $inSection = $false
        $solutionConfigs = @()
        foreach ($line in $lines) {
            if ($line -match '^\s*GlobalSection\(SolutionConfigurationPlatforms\)') { $inSection = $true; continue }
            if ($inSection -and $line -match '^\s*EndGlobalSection') { break }
            if ($inSection -and $line -match '^\s*(?<cfg>[^=]+?)\s*=\s*') { $solutionConfigs += $Matches['cfg'] }
        }
        ($solutionConfigs | Sort-Object) -join ';' | Should -Be 'Debug|x86;Release|x86'

        $mapped = $lines | Where-Object { $_ -match '^\s*\{[0-9A-Fa-f-]+\}\.(?<sol>[^.]+)\.(ActiveCfg|Build\.0)\s*=\s*(?<proj>.+)$' } | ForEach-Object {
            [void]($_ -match '^\s*\{[0-9A-Fa-f-]+\}\.(?<sol>[^.]+)\.(ActiveCfg|Build\.0)\s*=\s*(?<proj>.+)$')
            [pscustomobject]@{ Solution = $Matches['sol']; Project = $Matches['proj'].Trim() }
        }
        @($mapped | Where-Object { $_.Solution -notin @('Debug|x86', 'Release|x86') }).Count | Should -Be 0 -Because 'no project mapping may exist for another solution configuration'
        @($mapped | Where-Object { $_.Project -notmatch '\|(Win32|x86)$' }).Count | Should -Be 0 -Because 'vcxproj map to Win32 and csproj to x86'
    }
}
