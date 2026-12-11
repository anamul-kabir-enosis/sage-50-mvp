<#
.SYNOPSIS
Runs the Pester build-structure tests under build/tests.

.DESCRIPTION
Runs every *.Tests.ps1 file in this folder and writes an NUnit XML result file.
Pester tag conventions: a story tag (US1..US5), Guard for structural guards, Slow for tests that drive a real
MSBuild, vstest or launcher run, Polish for the final documentation check.
The exit code is the number of failed tests plus failed blocks and failed containers, so 0 means every test passed.

.PARAMETER SkipSlow
Excludes the tests tagged Slow (the fast structural run).

.PARAMETER Tag
Runs only the tests that carry one of these Pester tags.

.PARAMETER ExcludeTag
Excludes the tests that carry one of these Pester tags.

.PARAMETER ResultPath
Path of the NUnit XML result file. Default: TestResults/pester-build.xml (ignored by the TestResults rule).

.EXAMPLE
pwsh -NoProfile -File build/tests/Invoke-BuildTests.ps1 -SkipSlow

.EXAMPLE
pwsh -NoProfile -File build/tests/Invoke-BuildTests.ps1 -SkipSlow -Tag US1,Guard

.NOTES
Requires PowerShell 7.2+ and Pester 5.0 or later. Never loads Windows PowerShell's built-in Pester 3.4.0.
#>
#Requires -Version 7.2
[CmdletBinding()]
param(
    [switch]$SkipSlow,
    [string[]]$Tag,
    [string[]]$ExcludeTag,
    [string]$ResultPath = 'TestResults/pester-build.xml'
)

$ErrorActionPreference = 'Stop'

Import-Module Pester -MinimumVersion 5.0

$resultFile = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($ResultPath)
$resultFolder = Split-Path -Parent $resultFile
if (-not (Test-Path -LiteralPath $resultFolder)) {
    New-Item -ItemType Directory -Path $resultFolder -Force | Out-Null
}

# pwsh -File passes 'A,B' as one string, so split on commas
$Tag = @($Tag | ForEach-Object { $_ -split ',' } | Where-Object { $_ })
$excluded = @($ExcludeTag | ForEach-Object { $_ -split ',' } | Where-Object { $_ })
if ($SkipSlow -and ($excluded -notcontains 'Slow')) {
    $excluded += 'Slow'
}

$config = New-PesterConfiguration
$config.Run.Path = $PSScriptRoot
$config.Run.PassThru = $true
$config.Run.Exit = $false
if ($Tag) { $config.Filter.Tag = $Tag }
if ($excluded.Count -gt 0) { $config.Filter.ExcludeTag = $excluded }
$config.TestResult.Enabled = $true
$config.TestResult.OutputFormat = 'NUnitXml'
$config.TestResult.OutputPath = $resultFile
$config.Output.Verbosity = 'Detailed'

$result = Invoke-Pester -Configuration $config

$failed = $result.FailedCount + $result.FailedBlocksCount + $result.FailedContainersCount
exit $failed
