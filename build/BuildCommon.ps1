# Shared functions of build/build.ps1 and build/tests (WSA-02 T024).

$script:DefaultVsWhere = Join-Path ([Environment]::GetFolderPath('ProgramFilesX86')) 'Microsoft Visual Studio\Installer\vswhere.exe'

function Resolve-VsWhere {
    param([string]$VsWherePath)
    if ($VsWherePath) { return $VsWherePath }
    if (Test-Path -LiteralPath $script:DefaultVsWhere) { return $script:DefaultVsWhere }
    $cmd = Get-Command vswhere.exe -ErrorAction SilentlyContinue
    if ($cmd) { return $cmd.Source }
    return $null
}

function Get-VsInstallPaths {
    param([string]$VsWherePath, [string[]]$Requires)
    $vswhere = Resolve-VsWhere -VsWherePath $VsWherePath
    if (-not $vswhere) { return @() }
    $vsArgs = @('-all', '-products', '*', '-prerelease', '-property', 'installationPath')
    if ($Requires) { $vsArgs += @('-requires') + $Requires }
    @(& $vswhere @vsArgs 2>$null | Where-Object { $_ -and $_.Trim() })
}

function Find-VsToolingPath {
    <# Returns MSBuild.exe and vstest.console.exe, preferring the instance that carries the v142 toolset. #>
    [CmdletBinding()]
    param(
        [string]$VsWherePath
    )
    $preferred = @(Get-VsInstallPaths -VsWherePath $VsWherePath -Requires 'Microsoft.VisualStudio.Component.VC.14.29.16.11.x86.x64')
    $all = @(Get-VsInstallPaths -VsWherePath $VsWherePath)
    $msbuild = $null
    foreach ($root in @($preferred) + @($all)) {
        $candidate = Join-Path $root 'MSBuild\Current\Bin\MSBuild.exe'
        if (Test-Path -LiteralPath $candidate) { $msbuild = $candidate; break }
    }
    $vstest = $null
    foreach ($root in @($preferred) + @($all)) {
        $candidate = Join-Path $root 'Common7\IDE\Extensions\TestPlatform\vstest.console.exe'
        if (Test-Path -LiteralPath $candidate) { $vstest = $candidate; break }
    }
    [pscustomobject]@{ MSBuild = $msbuild; VsTest = $vstest }
}

function Test-RequiredComponents {
    <# Returns the required components that are missing (objects with id and name). A component with a "probe" is
       checked by file glob under every installation, because vswhere does not register some ids (C++/CLI). #>
    [CmdletBinding()]
    param(
        [string]$VsWherePath,
        [string]$ComponentFile = (Join-Path $PSScriptRoot 'required-components.json')
    )
    $components = @((Get-Content -LiteralPath $ComponentFile -Raw | ConvertFrom-Json).components)
    $allRoots = @(Get-VsInstallPaths -VsWherePath $VsWherePath)
    $missing = foreach ($component in $components) {
        $found = $false
        if ($component.PSObject.Properties['probe']) {
            foreach ($root in $allRoots) {
                if (Get-ChildItem -Path (Join-Path $root $component.probe) -ErrorAction SilentlyContinue) { $found = $true; break }
            }
        }
        else {
            $found = @(Get-VsInstallPaths -VsWherePath $VsWherePath -Requires $component.id).Count -gt 0
        }
        if (-not $found) { $component }
    }
    @($missing)
}

function Get-TestCaseFilter {
    [CmdletBinding()]
    param([string]$Filter, [switch]$Integration)
    $default = if ($Integration) { '' } else { 'TestCategory!=Integration&TestCategory!=UI&TestCategory!=Acceptance&TestCategory!=Smoke' }
    if ($Filter -and $default) { return "($Filter)&($default)" }
    if ($Filter) { return $Filter }
    return $default
}

function Get-DebugRuntimeDirectories {
    <# Returns the x86 v142 debug CRT and MFC folders of the Visual Studio redist. Debug binaries link these DLLs and
       they are not on PATH. #>
    [CmdletBinding()]
    param([string]$VsWherePath)
    foreach ($root in @(Get-VsInstallPaths -VsWherePath $VsWherePath)) {
        $pattern = Join-Path $root 'VC\Redist\MSVC\14.29*\debug_nonredist\x86\Microsoft.VC142.Debug*'
        Get-ChildItem -Path $pattern -Directory -ErrorAction SilentlyContinue | ForEach-Object FullName
    }
}

function Invoke-VstestRun {
    <# Runs vstest.console.exe per assembly. Zero matching tests is a warning, not a failure. Returns the worst exit code.
       RuntimeDirectories are prepended to PATH for the run only. #>
    [CmdletBinding()]
    param(
        [Parameter(Mandatory)][string[]]$TestAssemblies,
        [string]$Filter,
        [switch]$Integration,
        [string]$VsTestPath,
        [string]$VsWherePath,
        [string]$ResultsDirectory,
        [string[]]$RuntimeDirectories
    )
    if (-not $VsTestPath) { $VsTestPath = (Find-VsToolingPath -VsWherePath $VsWherePath).VsTest }
    if (-not $VsTestPath) { throw 'vstest.console.exe not found' }
    $expression = Get-TestCaseFilter -Filter $Filter -Integration:$Integration
    Write-Host "TestCaseFilter: $expression"
    if ($Integration) { Write-Host 'Integration category: included' }
    $worst = 0
    $originalPath = $env:PATH
    try {
        if ($RuntimeDirectories) { $env:PATH = (@($RuntimeDirectories) + $originalPath) -join [IO.Path]::PathSeparator }
        foreach ($assembly in $TestAssemblies) {
            $vsArgs = @($assembly, '/Platform:x86')
            if ($expression) { $vsArgs += "/TestCaseFilter:$expression" }
            if ($ResultsDirectory) { $vsArgs += "/ResultsDirectory:$ResultsDirectory"; $vsArgs += '/logger:trx' }
            $adapterDir = Split-Path -Parent $assembly
            if (Get-ChildItem -Path $adapterDir -Filter 'NUnit3.TestAdapter.dll' -ErrorAction SilentlyContinue) { $vsArgs += "/TestAdapterPath:$adapterDir" }
            $lines = New-Object System.Collections.Generic.List[string]
            & $VsTestPath @vsArgs 2>&1 | ForEach-Object { $t = "$_"; $lines.Add($t); Write-Host $t }
            $code = $LASTEXITCODE
            # vstest exits 1 when the filter matches no test in the assembly; zero tests passes
            $text = $lines -join "`n"
            if ($code -ne 0 -and $text -match 'No test matches the given testcase filter' -and $text -notmatch '(?m)^\s*Failed ') { $code = 0 }
            if ($code -gt $worst) { $worst = $code }
        }
    }
    finally { $env:PATH = $originalPath }
    return $worst
}

function ConvertTo-LockFileDriftMessage {
    <# Turns restore output that holds NU1004 (lock file inconsistent with the project) into a message naming each
       out-of-date packages.lock.json. Returns $null when the output holds no NU1004. #>
    [CmdletBinding()]
    param([string]$RestoreOutput)
    $locks = [System.Collections.Generic.List[string]]::new()
    foreach ($line in ($RestoreOutput -split '\r?\n')) {
        if ($line -notmatch 'NU1004') { continue }
        $lock = $null
        $direct = [regex]::Match($line, '[A-Za-z]:[^\[\]:*?"<>|]*?packages\.lock\.json|[^\s\[\]:*?"<>|]*packages\.lock\.json')
        if ($direct.Success) { $lock = $direct.Value }
        else {
            $project = [regex]::Match($line, '(?<p>[A-Za-z]:[^\[\]:*?"<>|]*?\.[a-z]*proj)')
            if ($project.Success) { $lock = Join-Path (Split-Path -Parent $project.Groups['p'].Value) 'packages.lock.json' }
        }
        if (-not $lock) { $lock = 'packages.lock.json (path not reported by restore)' }
        if (-not $locks.Contains($lock)) { $locks.Add($lock) }
    }
    if ($locks.Count -eq 0) { return $null }
    $nl = [Environment]::NewLine
    $names = ($locks | ForEach-Object { "  $_" }) -join $nl
    return "Restore failed (NU1004): these lock files are out of date:$nl$names$nl" + 'Run a restore without RestoreLockedMode, review the change and commit the updated lock file.'
}
