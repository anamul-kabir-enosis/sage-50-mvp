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

    # Per-file source items of a project: Compile/ClCompile Include values without a wildcard that point into the
    # project's own directory. Sources linked from another project (path leaves the directory) are intentional and skipped.
    function Get-PerFileSourceItems {
        param([string]$ProjectText, [string]$ProjectDir)
        $xml = [xml]$ProjectText
        $items = foreach ($node in $xml.SelectNodes("//*[(local-name()='Compile' or local-name()='ClCompile') and @Include]")) {
            $include = $node.GetAttribute('Include')
            if ($include -notmatch '[*?]') {
                $full = [System.IO.Path]::GetFullPath((Join-Path $ProjectDir ($include -replace '\\', '/')))
                if ($full.StartsWith($ProjectDir.TrimEnd('\', '/') + [System.IO.Path]::DirectorySeparatorChar, [System.StringComparison]::OrdinalIgnoreCase)) { $include }
            }
        }
        @($items)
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

    It 'Projects_Inspected_SourcesAreWildcardItemsAndIdHeadersAndReferencesUnchanged' -Tag 'Guard', 'FR-001', 'SC-007' {
        # fixture first: a hard-coded per-file Compile item must be detected, a wildcard item must not
        $fixtureDir = Join-Path $TestDrive 'Fixture'
        $hardCoded = '<Project><ItemGroup><ClCompile Include="One.cpp" /></ItemGroup></Project>'
        $wildcard = '<Project><ItemGroup><ClCompile Include="*.cpp" /><ClCompile Update="pch.cpp" /></ItemGroup></Project>'
        @(Get-PerFileSourceItems -ProjectText $hardCoded -ProjectDir $fixtureDir) | Should -Be @('One.cpp') -Because 'the guard must flag a per-file Compile item'
        @(Get-PerFileSourceItems -ProjectText $wildcard -ProjectDir $fixtureDir).Count | Should -Be 0 -Because 'the guard must accept wildcard items'

        $projects = @(Get-SolutionProjects)
        $projects.Count | Should -Be 16
        foreach ($project in $projects) {
            $perFile = @(Get-PerFileSourceItems -ProjectText (Get-Content -LiteralPath $project.Path -Raw) -ProjectDir (Split-Path -Parent $project.Path))
            ($perFile -join ',') | Should -Be '' -Because "$($project.Name) must select its own sources by wildcard so a later ticket adds files without editing the project"
        }

        # ID header ranges frozen in contracts/resource-ids.md
        $ranges = [ordered]@{ 'ids_shell.h' = @(100, 1999); 'ids_company.h' = @(2000, 2999); 'ids_session.h' = @(3000, 3499); 'ids_item.h' = @(5000, 5999); 'ids_invoice.h' = @(6000, 6999) }
        $seen = @{}
        foreach ($name in $ranges.Keys) {
            $text = Get-Content -LiteralPath (Join-Path $script:RepoRoot 'res' $name) -Raw
            $text | Should -Match ('range ' + $ranges[$name][0] + '-' + $ranges[$name][1]) -Because "$name states its frozen range"
            foreach ($m in [regex]::Matches($text, '(?m)^#define\s+(?<n>\w+)\s+(?<v>\d+)')) {
                $value = [int]$m.Groups['v'].Value
                $value | Should -BeGreaterOrEqual $ranges[$name][0] -Because "$($m.Groups['n'].Value) lies in the $name range"
                $value | Should -BeLessOrEqual $ranges[$name][1] -Because "$($m.Groups['n'].Value) lies in the $name range"
                $seen.ContainsKey($value) | Should -BeFalse -Because "ID value $value is unique across the headers"
                $seen[$value] = $m.Groups['n'].Value
            }
        }
        @((Get-Content -LiteralPath (Join-Path $script:RepoRoot 'res' 'ids_shell.h') | Where-Object { $_ -match '^#define' })).Count | Should -Be 13 -Because 'contracts/resource-ids.md freezes 13 symbols in ids_shell.h'
        @(Get-ChildItem -LiteralPath (Join-Path $script:RepoRoot 'res') -Filter 'ids_*.h').Count | Should -Be 5

        # the solution project list and reference lists equal the frozen contract (also asserted in the FR-001 test)
        @((Get-SolutionProjects).Name | Sort-Object) | Should -Be @($script:ContractGraph.Keys | Sort-Object)
        foreach ($project in $projects) {
            $actual = @(Get-ProjectReferenceNames -ProjectPath $project.Path | Sort-Object)
            ($actual -join ',') | Should -Be (@($script:ContractGraph[$project.Name] | Sort-Object) -join ',')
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

Describe 'Shared build properties' {
    It 'NativeProjects_Configured_CompileAtWarningLevel4AndManagedTreatWarningsAsErrors' -Tag 'US1', 'US1-AC6', 'FR-005' {
        $props = Get-Content -LiteralPath (Join-Path $script:RepoRoot 'build' 'Directory.Build.props') -Raw
        $props | Should -Match '<WarningLevel>Level4</WarningLevel>' -Because 'the shared props set /W4 for native projects'
        $props | Should -Match '<TreatWarningsAsErrors>true</TreatWarningsAsErrors>' -Because 'the shared props treat managed warnings as errors'

        foreach ($project in @(Get-SolutionProjects)) {
            $text = Get-Content -LiteralPath $project.Path -Raw
            switch ([System.IO.Path]::GetExtension($project.Path)) {
                '.vcxproj' {
                    $levels = [regex]::Matches($text, '<WarningLevel>([^<]+)</WarningLevel>') | ForEach-Object { $_.Groups[1].Value }
                    @($levels | Where-Object { $_ -ne 'Level4' }).Count | Should -Be 0 -Because "$($project.Name) must not lower the warning level"
                }
                '.csproj' {
                    $text | Should -Not -Match '<TreatWarningsAsErrors>false' -Because "$($project.Name) must not disable warnings-as-errors"
                    $text | Should -Not -Match '<NoWarn>' -Because "$($project.Name) must not suppress warnings"
                }
            }
        }
    }

    It 'Packages_Referenced_PinnedInVersionsPropsWithOneLockFilePerManagedProject' -Tag 'US1', 'FR-007' {
        $versions = Get-Content -LiteralPath (Join-Path $script:RepoRoot 'build' 'versions.props') -Raw
        $versions | Should -Match 'NUnit3TestAdapterVersion'

        $managed = @(Get-SolutionProjects | Where-Object { $_.Path -like '*.csproj' })
        $managed.Count | Should -Be 9
        foreach ($project in $managed) {
            $text = Get-Content -LiteralPath $project.Path -Raw
            foreach ($m in [regex]::Matches($text, '<PackageReference\s+Include="[^"]+"\s+Version="([^"]+)"')) {
                $m.Groups[1].Value | Should -Match '^\$\(\w+\)$' -Because "$($project.Name) must take package versions from build/versions.props"
            }
            Test-Path -LiteralPath (Join-Path (Split-Path -Parent $project.Path) 'packages.lock.json') | Should -BeTrue -Because "$($project.Name) needs a committed lock file"
        }
        (Get-Content -LiteralPath (Join-Path $script:RepoRoot 'build' 'Directory.Build.props') -Raw) | Should -Match 'RestoreLockedMode'
    }
}

Describe 'Launcher entry point' {
    It 'Launcher_MainMethod_HasStaThreadAttribute' -Tag 'US3', 'US3-AC1', 'FR-018' {
        $source = Get-Content -LiteralPath (Join-Path $script:RepoRoot 'src' 'managed' 'Workshop.Launcher' 'Program.cs') -Raw
        $source | Should -Match '\[STAThread\]\s*(?:internal|public|private)?\s*static\s+int\s+Main\s*\(' -Because 'the launcher Main must carry [STAThread] (FR-018)'
    }
}

Describe 'CI workflow' {
    BeforeAll {
        $script:WorkflowText = Get-Content -LiteralPath (Join-Path $script:RepoRoot '.github' 'workflows' 'build.yml') -Raw
        $script:AdrPath = Join-Path $script:RepoRoot 'docs' 'decisions' 'ADR-0002-ci-runner.md'
    }

    It 'Workflow_PullRequest_BuildsDebugAndReleaseAndUploadsLauncherAndPdbs' -Tag 'US4', 'US4-AC1', 'FR-015' {
        $text = $script:WorkflowText
        $text | Should -Match '(?m)^on:\s*\r?\n\s+pull_request:' -Because 'pull requests trigger the build'
        $text | Should -Match 'runs-on:\s*windows-' -Because 'the build needs a Windows runner'
        $text | Should -Match 'configuration:\s*\[\s*Debug\s*,\s*Release\s*\]' -Because 'both configurations build'
        $text | Should -Match 'RestoreLockedMode:\s*.?true.?' -Because 'CI restores in locked mode (FR-007)'
        $text | Should -Match 'build/build\.ps1\s+-Configuration\s+\$\{\{\s*matrix\.configuration\s*\}\}.*-Test' -Because 'each job builds and tests through build.ps1'
        $text | Should -Match 'upload-artifact' -Because 'the run publishes artifacts'
        $text | Should -Match 'Workshop\.Launcher\.exe' -Because 'the launcher executable is uploaded'
        $text | Should -Match '\*\.pdb' -Because 'PDBs are uploaded'
    }

    It 'Workflow_EnvBlocks_HaveNoDuplicateKeys' -Tag 'US4', 'FR-015' {
        $keys = $null
        foreach ($line in ($script:WorkflowText -split '\r?\n')) {
            if ($line -match '^(?<indent>\s*)env:\s*$') {
                $keys = @{}
                $envIndent = $Matches['indent'].Length
            }
            elseif ($null -ne $keys -and $line -match '^(?<indent>\s+)(?<key>[A-Za-z_][\w-]*):' -and $Matches['indent'].Length -gt $envIndent) {
                $keys.ContainsKey($Matches['key']) | Should -BeFalse -Because "env key '$($Matches['key'])' must not repeat"
                $keys[$Matches['key']] = $true
            }
            else { $keys = $null }
        }
    }

    It 'Workflow_MissingComponents_AreInstalledBeforeBuildAndCheckResultIsRecordedInAdr' -Tag 'US4', 'US4-AC3', 'FR-016' {
        $text = $script:WorkflowText
        $check = $text.IndexOf('required-components.json')
        $install = $text.IndexOf('vs_installer')
        $build = $text.IndexOf('build/build.ps1')
        $check | Should -BeGreaterThan -1 -Because 'the workflow checks the component list'
        $install | Should -BeGreaterThan -1 -Because 'the workflow installs missing components'
        $check | Should -BeLessThan $build -Because 'the check runs before the build'
        $install | Should -BeLessThan $build -Because 'the install runs before the build'

        $adr = Get-Content -LiteralPath $script:AdrPath -Raw
        $adr | Should -Match '(?m)^##\s+Component check result' -Because 'the ADR has a check-result section'
        $section = [regex]::Match($adr, '(?ms)^##\s+Component check result\s*(?<body>.*?)(?=^##\s|\z)').Groups['body'].Value.Trim()
        $section.Length | Should -BeGreaterThan 0 -Because 'the section is not empty'
        $section | Should -Match 'pending first run|https://github\.com/\S+/actions/runs/\d+' -Because 'it holds the marker or the recorded run'
        $adr | Should -Match 'self-hosted' -Because 'the ADR states the self-hosted fallback'
    }
}

Describe 'Shell and task resources' {
    It 'ResourceScripts_Inspected_PerFeatureRc2FilesExistAreEmptyAndIncludedByTheirRc' -Tag 'US5', 'US5-AC5', 'FR-013' {
        $cases = @(
            @{ Rc = 'src/native/Workshop.Shell/Workshop.Shell.rc'; Rc2 = 'src/native/Workshop.Shell/res/company.rc2'; Include = 'company.rc2' },
            @{ Rc = 'src/native/Workshop.Tasks/Workshop.Tasks.rc'; Rc2 = 'src/native/Workshop.Tasks/res/item.rc2'; Include = 'item.rc2' },
            @{ Rc = 'src/native/Workshop.Tasks/Workshop.Tasks.rc'; Rc2 = 'src/native/Workshop.Tasks/res/invoice.rc2'; Include = 'invoice.rc2' }
        )
        foreach ($case in $cases) {
            $rc2 = Join-Path $script:RepoRoot $case.Rc2
            $rc = Join-Path $script:RepoRoot $case.Rc
            Test-Path -LiteralPath $rc2 | Should -BeTrue -Because "$($case.Rc2) must exist"
            Test-Path -LiteralPath $rc | Should -BeTrue -Because "$($case.Rc) must exist"
            ([System.IO.File]::ReadAllText($rc2)).Trim([char]0xFEFF, "`r", "`n", ' ', "`t").Length | Should -Be 0 -Because "$($case.Rc2) is empty in this ticket"
            (Get-Content -LiteralPath $rc -Raw) | Should -Match ('#include\s+"res[\\/]' + [regex]::Escape($case.Include) + '"') -Because "$($case.Rc) includes $($case.Include)"
        }
    }

    It 'MenuAndHandlerSources_Scanned_ContainNoNumericLiteralCommandIds' -Tag 'US5', 'FR-011' {
        $shell = Join-Path $script:RepoRoot 'src' 'native' 'Workshop.Shell'
        $files = @(Get-ChildItem -LiteralPath $shell -File | Where-Object { $_.Name -match '^(Cmd.*\.cpp|MainFrm\.(cpp|h)|CommandHandlers\.h|.*\.rc)$' })
        $files.Count | Should -BeGreaterOrEqual 6 -Because 'the handler sources must be scanned'
        $literal = '(ON_COMMAND|ON_UPDATE_COMMAND_UI|ON_COMMAND_RANGE)\s*\(\s*\d|MENUITEM\s+"[^"]*"\s*,\s*\d|\{\s*\d+\s*,\s*&'
        foreach ($file in $files) {
            (Get-Content -LiteralPath $file.FullName -Raw) | Should -Not -Match $literal -Because "$($file.Name) must use symbolic ids from res/ids_*.h"
        }
    }

    It 'StubSources_Listed_AllElevenStubFilesExist' -Tag 'US5', 'FR-014' {
        $expected = @(
            'src/native/Workshop.Shell/CmdCompany.cpp', 'src/native/Workshop.Shell/CmdMaintain.cpp', 'src/native/Workshop.Shell/CmdTasks.cpp',
            'src/native/Workshop.Shell/CmdLists.cpp', 'src/native/Workshop.Shell/CmdSession.cpp',
            'src/bridge/Workshop.Bridge/BridgeHost.cpp', 'src/bridge/Workshop.Bridge/BridgeMasters.cpp', 'src/bridge/Workshop.Bridge/BridgeProvisioning.cpp',
            'src/bridge/Workshop.Bridge/BridgeInvoiceList.cpp', 'src/bridge/Workshop.Bridge/BridgeAccountingView.cpp', 'src/bridge/Workshop.Bridge/BridgeSession.cpp'
        )
        $expected.Count | Should -Be 11
        foreach ($path in $expected) {
            Test-Path -LiteralPath (Join-Path $script:RepoRoot $path) | Should -BeTrue -Because "$path is one of the eleven stub files"
        }
    }
}

Describe 'Documentation' {
    It 'Docs_Inspected_ContainProjectMapRequiredComponentsAndMenuIdTable' -Tag 'US5', 'FR-016', 'FR-017', 'FR-020' {
        $build = Get-Content -LiteralPath (Join-Path $script:RepoRoot 'docs' 'build.md') -Raw
        $build | Should -Match '(?m)^##\s+Project map' -Because 'docs/build.md has the project map (SUC003)'
        foreach ($name in $script:ContractGraph.Keys) {
            $build | Should -Match ([regex]::Escape($name)) -Because "the project map lists $name"
        }
        $components = (Get-Content -LiteralPath (Join-Path $script:RepoRoot 'build' 'required-components.json') -Raw | ConvertFrom-Json).components
        foreach ($component in $components) {
            $build | Should -Match ([regex]::Escape($component.id)) -Because 'docs/build.md lists every required component'
        }

        $adr = Join-Path $script:RepoRoot 'docs' 'decisions' 'ADR-0002-ci-runner.md'
        Test-Path -LiteralPath $adr | Should -BeTrue -Because 'the CI runner decision is recorded (FR-016)'

        $testing = Get-Content -LiteralPath (Join-Path $script:RepoRoot 'docs' 'testing.md') -Raw
        $ids = Get-Content -LiteralPath (Join-Path $script:RepoRoot 'res' 'ids_shell.h')
        $commands = @($ids | Where-Object { $_ -match '^#define\s+(?<n>ID_[A-Z_]+)\s+(?<v>\d+)' } | ForEach-Object { [pscustomobject]@{ Name = $Matches['n']; Value = $Matches['v'] } })
        $commands.Count | Should -Be 11 -Because 'ids_shell.h defines eleven menu commands'
        foreach ($command in $commands) {
            $testing | Should -Match ('`' + $command.Name + '`\s*\|\s*' + $command.Value + '\s*\|') -Because "docs/testing.md lists $($command.Name) with its value"
        }
    }

    It 'Docs_Inspected_ContainOwnershipRuleAndEvidenceFiles' -Tag 'Polish', 'FR-019', 'FR-021' {
        $claude = Get-Content -LiteralPath (Join-Path $script:RepoRoot 'CLAUDE.md') -Raw
        $claude | Should -Match 'may add source files to a project it owns' -Because 'CLAUDE.md carries the ownership rule (FR-021)'
        $claude | Should -Match 'contract-change' -Because 'the rule names the contract-change issue'
        $evidence = Join-Path $script:RepoRoot 'docs' 'evidence' 'WSA-02'
        (Get-ChildItem -LiteralPath $evidence -Filter '*.md' -File).Count | Should -BeGreaterThan 0 -Because 'evidence files exist (FR-019)'
    }
}
