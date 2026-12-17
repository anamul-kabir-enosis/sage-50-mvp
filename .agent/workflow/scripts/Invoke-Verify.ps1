<#
.SYNOPSIS
  Runs one verify command for a feature: loads feature-env.ps1, runs in the worktree, saves the whole output to
  FEATURE_DIR/.scratchpad/verify-<Name>.log, prints PASS or FAIL with the error lines only, and records
  workflow-state.json -> test_session. PASS / FAIL comes from the exit code of the command; a filter that matches no test is a FAIL.
  -Batch red   : a failing test run is expected. The worker checks that the listed failures are the new tests.
  -Batch final : also builds Release, refuses a worktree with uncommitted tracked changes, and records
                 test_session.final_verify {status, commit, at}, which the push checks require.
  -Impact none : runs no command. With -Batch final, allowed only when primary_verification is none (docs tickets).
.EXAMPLE
  ./Invoke-Verify.ps1 -FeatureDir <fd> -Batch green -Name US1-green -Impact unit-managed -Command 'pwsh -File build/build.ps1 -Configuration Debug -Test -Filter "TestCategory=Unit&FullyQualifiedName~Money"'
#>
[CmdletBinding()]
param(
    [string]$FeatureDir,
    [Parameter(Mandatory)][ValidateSet('red', 'green', 'final')][string]$Batch,
    [string]$Name,
    [Parameter(Mandatory)][ValidateSet('none', 'build-only', 'unit-managed', 'unit-native', 'integration-db', 'ui-automation', 'acceptance-full')][string]$Impact,
    [string]$Command,
    [int]$MaxLines = 25
)
#Requires -Version 7.2
Import-Module (Join-Path $PSScriptRoot 'WorkflowLib.psm1') -Force
$ErrorActionPreference = 'Stop'

$fd = Resolve-WfFeatureDir $FeatureDir
$wf = Read-WfJson (Get-WorkflowPath $fd)
if (-not $Name) { $Name = $Batch }
$log = Join-Path $fd ('.scratchpad/verify-{0}.log' -f ($Name -replace '[^\w.-]+', '-'))
New-Item -ItemType Directory -Force -Path (Split-Path $log) | Out-Null

if ($Impact -eq 'none') {
    if ($Batch -eq 'final' -and @($wf.primary_verification | Where-Object { $_ -ne 'none' }).Count) {
        throw "-Batch final -Impact none is for docs-only tickets; this ticket verifies $(@($wf.primary_verification) -join ', ')."
    }
} elseif (-not $Command) { throw '-Command is required unless -Impact is none.' }

$head = Get-WfWorktreeHead $fd
if ($Batch -eq 'final') {
    $dirty = @(git -C $wf.worktree status --porcelain --untracked-files=no)
    if ($dirty) { throw "Commit the tracked changes before the final verify, so that it covers HEAD: $($dirty -join '; ')" }
}

# Runs one command line in a child pwsh, in the worktree, with the feature's environment. Returns its exit code.
function Invoke-Logged([string]$CommandLine, [string]$LogPath) {
    $envFile = Join-Path $fd 'feature-env.ps1'
    $tmp = Join-Path $fd ".scratchpad/.verify-$([guid]::NewGuid().ToString('N').Substring(0, 8)).ps1"
    $body = @()
    if (Test-Path -LiteralPath $envFile) { $body += ". '$($envFile -replace "'", "''")'" }
    $body += "Set-Location -LiteralPath '$($wf.worktree -replace "'", "''")'", '$global:LASTEXITCODE = 0', $CommandLine, 'if (-not $?) { if ($LASTEXITCODE) { exit $LASTEXITCODE } else { exit 1 } }', 'exit $LASTEXITCODE'
    [System.IO.File]::WriteAllText($tmp, ($body -join "`n") + "`n", [System.Text.UTF8Encoding]::new($false))
    try {
        Add-Content -LiteralPath $LogPath -Value "> $CommandLine" -Encoding utf8
        & (Get-Process -Id $PID).Path -NoProfile -NonInteractive -File $tmp *>&1 | ForEach-Object { "$_" } | Add-Content -LiteralPath $LogPath -Encoding utf8
        $code = $LASTEXITCODE
        Add-Content -LiteralPath $LogPath -Value "exit=$code" -Encoding utf8
        return $code
    } finally { Remove-Item -LiteralPath $tmp -ErrorAction SilentlyContinue }
}

Set-Content -LiteralPath $log -Value "# $($wf.ticket_key) verify $Name ($Batch, $Impact) at $head" -Encoding utf8
$code = 0; $build = $null
if ($Impact -ne 'none') {
    $code = Invoke-Logged $Command $log
    if ($Batch -eq 'final') {
        $build = if ($code -eq 0) { 'Debug pass' } else { 'Debug fail' }
        if ($code -eq 0) {
            $rel = Invoke-Logged "pwsh -NoProfile -File $((Get-WfConfig).build.script) -Configuration Release" $log
            $build = if ($rel -eq 0) { 'Debug+Release pass' } else { 'Debug pass, Release fail' }
            $code = $rel
        }
    }
}
$digest = Get-WfVerifyDigest -Lines @(Get-Content -LiteralPath $log -Encoding utf8) -ExitCode $code -MaxLines $MaxLines
# A run whose filter matched no test exits 0 but verifies nothing.
if ($digest.status -eq 'FAIL' -and $code -eq 0) { $code = 1 }

$statePath = Get-StatePath $fd
$state = Read-WfJson $statePath
$ts = $state.test_session
$ts.last_verify_command = if ($Command) { $Command } else { 'none' }
$ts.last_impact = $Impact
if ($build) { $ts.last_build = $build } elseif ($Impact -ne 'none' -and $Batch -ne 'red') { $ts.last_build = if ($code -eq 0) { 'Debug pass' } else { 'Debug fail' } }
if ($code -eq 0 -and $Impact -in 'integration-db', 'ui-automation', 'acceptance-full') { $ts.db_ready = $true }
if ($Batch -eq 'final') { $ts['final_verify'] = [ordered]@{ status = $(if ($code -eq 0) { 'pass' } else { 'fail' }); commit = $head; at = Get-UtcStamp; command = $ts.last_verify_command; impact = $Impact } }
Write-WfJson $state $statePath

"$($digest.status)  batch: $Batch  log: $($log -replace '\\', '/')"
$digest.summary
$digest.errors
if ($digest.more) { "... $($digest.more) more error lines in the log" }
exit $(if ($code -eq 0) { 0 } else { 1 })
