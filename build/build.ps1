<#
.SYNOPSIS
Builds Workshop.sln for x86 and optionally runs the tests.

.DESCRIPTION
Contract: specs/wsa-02-multi-project-x86-solution/contracts/build-command.md. There is no platform parameter:
the script always builds Platform=x86. Exit codes: 0 success, 1 build/restore/test failure, 2 missing component or tool.
#>
#Requires -Version 7.2
[CmdletBinding()]
param(
    [Parameter(Mandatory)]
    [ValidateSet('Debug', 'Release')]
    [string]$Configuration,
    [switch]$Clean,
    [switch]$Test,
    [switch]$Integration,
    [string]$Filter,
    [string]$VsWherePath
)

$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'BuildCommon.ps1')

$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path

$missing = @(Test-RequiredComponents -VsWherePath $VsWherePath)
if ($missing.Count -gt 0) {
    foreach ($component in $missing) {
        [Console]::Error.WriteLine("Missing Visual Studio component: $($component.id) ($($component.name)). Install it with the Visual Studio Installer, see docs/build.md.")
    }
    exit 2
}

$tooling = Find-VsToolingPath -VsWherePath $VsWherePath
if (-not $tooling.MSBuild) {
    [Console]::Error.WriteLine('MSBuild.exe not found by vswhere. Install Visual Studio Build Tools, see docs/build.md.')
    exit 2
}
if ($Test -and -not $tooling.VsTest) {
    [Console]::Error.WriteLine('vstest.console.exe not found. Install Microsoft.VisualStudio.Component.TestTools.BuildTools, see docs/build.md.')
    exit 2
}

$solution = Join-Path $repoRoot 'Workshop.sln'
$logDir = Join-Path $repoRoot 'out/logs'
New-Item -ItemType Directory -Path $logDir -Force | Out-Null
$common = @("/p:Configuration=$Configuration", '/p:Platform=x86', '/nologo', '/v:q', '/clp:Summary;ErrorsOnly;WarningsOnly')

$restoreArgs = @($solution, '/t:Restore') + $common
if ($env:CI -eq 'true') { $restoreArgs += '/p:RestoreLockedMode=true' }
$restoreLines = New-Object System.Collections.Generic.List[string]
& $tooling.MSBuild @restoreArgs 2>&1 | ForEach-Object { $text = "$_"; $restoreLines.Add($text); Write-Host $text }
if ($LASTEXITCODE -ne 0) {
    $drift = ConvertTo-LockFileDriftMessage -RestoreOutput ($restoreLines -join [Environment]::NewLine)
    if ($drift) { [Console]::Error.WriteLine($drift) }
    [Console]::Error.WriteLine('Restore failed.')
    exit 1
}

if ($Clean) {
    & $tooling.MSBuild $solution '/t:Clean' @common
    if ($LASTEXITCODE -ne 0) { [Console]::Error.WriteLine('Clean failed.'); exit 1 }
}

& $tooling.MSBuild $solution '/m' @common "/bl:$(Join-Path $logDir "build-$Configuration.binlog")"
if ($LASTEXITCODE -ne 0) { [Console]::Error.WriteLine('Build failed.'); exit 1 }

$outputCheck = Join-Path $PSScriptRoot 'Test-BuildOutputs.ps1'
& pwsh -NoProfile -File $outputCheck -Configuration $Configuration *> $null
if ($LASTEXITCODE -ne 0) { [Console]::Error.WriteLine('Output check failed.'); exit 1 }

if ($Test) {
    $outDir = Join-Path $repoRoot "out/$Configuration"
    $assemblies = @(Get-ChildItem -Path $outDir -File | Where-Object { $_.Name -like '*.Tests.dll' -or $_.Name -eq 'Workshop.Acceptance.dll' } | ForEach-Object FullName)
    $runtime = @(if ($Configuration -eq 'Debug') { Get-DebugRuntimeDirectories -VsWherePath $VsWherePath })
    $code = Invoke-VstestRun -TestAssemblies $assemblies -Filter $Filter -Integration:$Integration -VsTestPath $tooling.VsTest -RuntimeDirectories $runtime
    if ($code -ne 0) { [Console]::Error.WriteLine("Tests failed (vstest exit code $code)."); exit 1 }
}
exit 0
