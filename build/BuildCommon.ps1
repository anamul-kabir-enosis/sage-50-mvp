# Shared functions of build/build.ps1 and build/tests. Skeleton: the bodies arrive in WSA-02 T024.

function Find-VsToolingPath {
    [CmdletBinding()]
    param(
        [string]$VsWherePath
    )
    throw [System.NotImplementedException]::new('Find-VsToolingPath is a skeleton (WSA-02 T024).')
}

function Test-RequiredComponents {
    [CmdletBinding()]
    param(
        [string]$VsWherePath,
        [string]$ComponentFile = (Join-Path $PSScriptRoot 'required-components.json')
    )
    throw [System.NotImplementedException]::new('Test-RequiredComponents is a skeleton (WSA-02 T024).')
}

function Invoke-VstestRun {
    [CmdletBinding()]
    param(
        [Parameter(Mandatory)][string[]]$TestAssemblies,
        [string]$Filter,
        [switch]$Integration
    )
    throw [System.NotImplementedException]::new('Invoke-VstestRun is a skeleton (WSA-02 T024).')
}
