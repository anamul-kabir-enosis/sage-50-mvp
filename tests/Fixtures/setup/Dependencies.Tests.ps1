Describe 'Dependencies' {
    BeforeAll {
        $repo = (Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
        $document = Join-Path $repo 'docs\dependencies.md'
        $propsPath = Join-Path $repo 'build\versions.props'
        $props = [xml](Get-Content -LiteralPath $propsPath -Raw)

        function Get-PropValue([string]$Name) {
            $props.SelectSingleNode("/Project/PropertyGroup/$Name").InnerText
        }

        $npgsqlVersion = Get-PropValue 'NpgsqlVersion'
        $pins = @($props.SelectNodes('/Project/ItemGroup/PackagePin'))

        # Documentation and the generated lock files are not build inputs that a pin change has to edit by hand.
        $buildInputs = @(git -C $repo ls-files --cached --others --exclude-standard | Where-Object {
                $_ -notlike 'docs/*' -and $_ -notlike '*.md' -and $_ -notlike '*packages.lock.json' -and $_ -ne 'build/versions.props'
            })
    }

    It 'DependenciesDoc_Read_EveryRowHasExactVersionLicenceSourceAndAdoIsInBox' -Tag 'US7-AC1' {
        Test-Path -LiteralPath $document -PathType Leaf | Should -BeTrue -Because 'docs/dependencies.md must exist'

        $rows = @{}
        foreach ($line in [IO.File]::ReadAllLines($document)) {
            if ($line -notmatch '^\|') { continue }
            $cells = @($line.Trim().Trim('|').Split('|') | ForEach-Object { $_.Trim() })
            if ($cells[0] -eq 'Component' -or $cells[0] -match '^-+$') { continue }
            $rows.ContainsKey($cells[0]) | Should -BeFalse -Because "$($cells[0]) must have one row"
            $rows[$cells[0]] = $cells
        }

        $expected = [ordered]@{
            'PostgreSQL'          = Get-PropValue 'PostgreSqlReferenceVersion'
            'psqlODBC x86 driver' = Get-PropValue 'PsqlOdbcVersion'
            'ADO (ADODB)'         = '6.1'
        }
        foreach ($pin in $pins) {
            $expected[$pin.Include] = $pin.Version.Replace('$(NpgsqlVersion)', $npgsqlVersion)
        }

        foreach ($component in $expected.Keys) {
            $rows.ContainsKey($component) | Should -BeTrue -Because "$component needs a row"
            $cells = $rows[$component]
            $cells.Count | Should -Be 5 -Because "$component has the five columns"
            $cells[1] | Should -Match ('^' + [regex]::Escape($expected[$component]) + '(?![\d.])') -Because "$component states its exact version first"
            $cells[2] | Should -Not -BeNullOrEmpty -Because "$component needs a licence"
            if ($component -eq 'ADO (ADODB)') {
                ($cells -join ' ') | Should -Match 'in-box with Windows' -Because 'ADO is supplied by Windows'
            } else {
                $cells[3] | Should -Match 'nuget\.org|postgresql\.org' -Because "$component needs a public source"
            }
        }
    }

    It 'PinSource_NpgsqlVersionChanged_OnlyVersionsPropsNeedsEditing' -Tag 'US7-AC3' {
        $npgsqlVersion | Should -Match '^\d+\.\d+\.\d+$'
        $literal = '(?<![\d.])' + [regex]::Escape($npgsqlVersion) + '(?!\d)'

        $buildInputs.Count | Should -BeGreaterThan 0
        $offenders = @($buildInputs | Where-Object {
                $path = Join-Path $repo $_
                (Test-Path -LiteralPath $path -PathType Leaf) -and [regex]::IsMatch([IO.File]::ReadAllText($path), $literal)
            })
        $offenders | Should -BeNullOrEmpty -Because 'no other build input may carry the Npgsql version'
        [regex]::Matches([IO.File]::ReadAllText($propsPath), $literal).Count | Should -Be 1 -Because 'the pin is written once'

        $references = @($buildInputs | Where-Object { $_ -match '\.(csproj|vcxproj|props|targets)$' } | ForEach-Object {
                ([xml](Get-Content -LiteralPath (Join-Path $repo $_) -Raw)).SelectNodes("//*[local-name()='PackageReference' and @Include='Npgsql']")
            })
        $references.Count | Should -BeGreaterThan 0
        foreach ($reference in $references) { $reference.Version | Should -BeExactly '$(NpgsqlVersion)' }

        $pin = $pins | Where-Object { $_.Include -eq 'Npgsql' }
        $pin.Version | Should -BeExactly '$(NpgsqlVersion)'
        $pin.AssemblyVersion | Should -BeExactly '$(NpgsqlVersion).0' -Because 'RED: the assembly version the start check expects must follow the pin'
    }
}
