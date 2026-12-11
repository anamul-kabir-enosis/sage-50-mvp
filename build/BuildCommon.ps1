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

function Invoke-VstestRun {
    <# Runs vstest.console.exe per assembly. Zero matching tests is a warning, not a failure. Returns the worst exit code. #>
    [CmdletBinding()]
    param(
        [Parameter(Mandatory)][string[]]$TestAssemblies,
        [string]$Filter,
        [switch]$Integration,
        [string]$VsTestPath,
        [string]$VsWherePath,
        [string]$ResultsDirectory
    )
    if (-not $VsTestPath) { $VsTestPath = (Find-VsToolingPath -VsWherePath $VsWherePath).VsTest }
    if (-not $VsTestPath) { throw 'vstest.console.exe not found' }
    $expression = Get-TestCaseFilter -Filter $Filter -Integration:$Integration
    Write-Host "TestCaseFilter: $expression"
    if ($Integration) { Write-Host 'Integration category: included' }
    $worst = 0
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
    return $worst
}
