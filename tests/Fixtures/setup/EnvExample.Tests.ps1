Describe 'EnvExample' {
    BeforeAll {
        $repo = (Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
        $example = Join-Path $repo '.env.example'
        $required = @('WSA_APP_PASSWORD', 'WSA_PROVISIONER_PASSWORD', 'WSA_PG_ADMIN_PASSWORD')
        $optional = @('WSA_PG_ADMIN_ROLE', 'WSA_PG_HOST', 'WSA_PG_PORT', 'WSA_ODBC_DRIVER', 'WSA_CATALOG_DB',
            'WSA_TEST_DB_PREFIX', 'WSA_PROOF_EXCHANGE_FILE', 'WSA_VSTEST_PATH', 'WSA_ALLOW_TZ_CHANGE')
    }

    It 'EnvExample_Read_ListsEveryVariableNameWithPlaceholderAndLocalEnvIsIgnored' -Tag 'US6-AC2' {
        Test-Path -LiteralPath $example -PathType Leaf | Should -BeTrue -Because 'RED: .env.example is missing'

        $active = @{}
        $commented = @{}
        foreach ($line in [IO.File]::ReadAllLines($example)) {
            if ($line -cmatch '^\s*(?<off>#\s*)?(?<name>[A-Z][A-Z0-9_]*)=(?<value>.*)$') {
                $target = if ($Matches.ContainsKey('off')) { $commented } else { $active }
                $target[$Matches['name']] = $Matches['value'].Trim()
            } else {
                $line | Should -Match '^\s*(#.*)?$' -Because 'only comments, blank lines and NAME=value lines belong here'
            }
        }

        # An optional name stays commented out, so that a copy of this file keeps the built-in default.
        @($active.Keys | Sort-Object) | Should -Be @($required | Sort-Object)
        foreach ($name in $optional) { $commented.ContainsKey($name) | Should -BeTrue -Because "$name must be listed" }
        foreach ($value in @($active.Values) + @($commented.Values)) { $value | Should -BeExactly 'change-me' }

        git -C $repo check-ignore --quiet .env
        $LASTEXITCODE | Should -Be 0 -Because '.env must be ignored'
        @(git -C $repo ls-files -- .env) | Should -BeNullOrEmpty
        git -C $repo check-ignore --quiet .env.example
        $LASTEXITCODE | Should -Be 1 -Because '.env.example must be committable'
    }
}
