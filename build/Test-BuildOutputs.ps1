<#
.SYNOPSIS
Inspects the binaries in out/<Configuration>. Skeleton: the inspection arrives in WSA-02 T031 and T034.

.DESCRIPTION
The finished script emits one object per EXE and DLL (Name, Kind, Machine, Requires32Bit, HasPdb, Exports).
The skeleton emits nothing.
#>
#Requires -Version 7.2
[CmdletBinding()]
param(
    [Parameter(Mandatory)]
    [ValidateSet('Debug', 'Release')]
    [string]$Configuration,
    [switch]$RunLauncher
)

$ErrorActionPreference = 'Stop'
Write-Warning 'Test-BuildOutputs.ps1 is a skeleton: no binary is inspected yet.'
