<#
.SYNOPSIS
  Reduces a build or test log to what a worker needs: PASS / FAIL / UNKNOWN plus the error lines (capped). The full log stays on disk.
  Prefer Invoke-Verify.ps1, which runs the command and knows its exit code. Use this for a log that already exists.
  Usage: Get-VerifyDigest.ps1 -Log <file> [-ExitCode <n>] [-MaxLines 25]   or   <command> 2>&1 | Tee-Object <file> | Get-VerifyDigest.ps1
  Exit code: 0 = pass, 1 = fail, 2 = unknown (no exit code given and no result line recognised: never treat it as a pass).
#>
[CmdletBinding()]
param(
    [string]$Log,
    [Nullable[int]]$ExitCode,
    [int]$MaxLines = 25,
    [Parameter(ValueFromPipeline)]$InputObject
)
begin { $piped = [System.Collections.Generic.List[string]]::new() }
process { if ($null -ne $InputObject) { $piped.Add([string]$InputObject) } }
end {
    #Requires -Version 7.2
    Import-Module (Join-Path $PSScriptRoot 'WorkflowLib.psm1') -Force
    $lines = if ($Log) { @(Get-Content -LiteralPath $Log -Encoding utf8) } else { @($piped) }
    $d = Get-WfVerifyDigest -Lines $lines -ExitCode $ExitCode -MaxLines $MaxLines
    $d.status + $(if ($Log) { "  log: $Log" })
    $d.summary
    $d.errors
    if ($d.more) { "... $($d.more) more error lines in the log" }
    exit $(switch ($d.status) { 'PASS' { 0 } 'FAIL' { 1 } default { 2 } })
}
