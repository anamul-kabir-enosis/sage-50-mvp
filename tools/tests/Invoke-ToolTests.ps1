<#
.SYNOPSIS
Runs the ticket-local Pester tests of the repository tools.

.DESCRIPTION
Runs every *.Tests.ps1 file under tools/tests and writes an NUnit XML result file.
The exit code is the number of failed tests plus failed blocks and failed containers
(discovery or parse errors), so 0 means every test passed.

.PARAMETER ResultPath
Path of the NUnit XML result file, relative to the current folder or absolute.
The parent folder is created when it does not exist.
Default: TestResults/pester-tools.xml (ignored by the [Tt]est[Rr]esult*/ rule).

.EXAMPLE
pwsh -NoProfile -File tools/tests/Invoke-ToolTests.ps1

.EXAMPLE
pwsh -NoProfile -File tools/tests/Invoke-ToolTests.ps1 -ResultPath docs/evidence/WSA-01/pester-green.xml

.NOTES
Requires PowerShell 7.2+ and Pester 5.0 or later (Import-Module Pester -MinimumVersion 5.0).
Never loads Windows PowerShell's built-in Pester 3.4.0. Tested with Pester major version 6.x,
observed on Pester 6.2.0.
Does not use Invoke-Pester -CI: -CI writes testResults.xml to the current folder, which git does not ignore.
#>
#Requires -Version 7.2
[CmdletBinding()]
param(
    [string]$ResultPath = 'TestResults/pester-tools.xml'
)

$ErrorActionPreference = 'Stop'

Import-Module Pester -MinimumVersion 5.0

$resultFile = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($ResultPath)
$resultFolder = Split-Path -Parent $resultFile
if (-not (Test-Path -LiteralPath $resultFolder)) {
    New-Item -ItemType Directory -Path $resultFolder -Force | Out-Null
}

$config = New-PesterConfiguration
$config.Run.Path = $PSScriptRoot
$config.Run.PassThru = $true
$config.Run.Exit = $false
$config.TestResult.Enabled = $true
$config.TestResult.OutputFormat = 'NUnitXml'
$config.TestResult.OutputPath = $resultFile
$config.Output.Verbosity = 'Detailed'

$result = Invoke-Pester -Configuration $config

$failed = $result.FailedCount + $result.FailedBlocksCount + $result.FailedContainersCount
exit $failed
