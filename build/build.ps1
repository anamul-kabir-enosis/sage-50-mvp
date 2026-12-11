<#
.SYNOPSIS
Builds Workshop.sln for x86 and optionally runs the tests. Skeleton: the behaviour arrives in WSA-02 T025.

.DESCRIPTION
Contract: specs/wsa-02-multi-project-x86-solution/contracts/build-command.md. There is no platform parameter:
the finished script always builds Platform=x86.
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

[Console]::Error.WriteLine('build.ps1 is a skeleton: the build is not implemented yet (WSA-02 T025).')
exit 1
