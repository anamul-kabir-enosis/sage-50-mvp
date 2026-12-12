<#
.SYNOPSIS
  Builds the solution (Debug|x86, including Workshop.Native.Tests), runs the one managed dual-path self-test
  and tees its console output to the evidence file.
.NOTES
  Exit codes: 0 the self-test printed MATCH, 10 missing variable, 1 build failure or no MATCH.
  Needs the wsa_proof database (db/proof/Initialize-ProofDb.ps1). The password comes from the environment or the
  git-ignored .env, never from an argument.
#>
#Requires -Version 7.2
[CmdletBinding()]
param(
    [string]$OutputPath
)

$output = $OutputPath
$repoRoot = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
. (Join-Path $repoRoot 'tools\dev-setup.ps1')
. (Join-Path $repoRoot 'build\BuildCommon.ps1')
if (-not $output) { $output = Join-Path $repoRoot 'docs\evidence\WSA-05\selftest-output.txt' }

Import-DotEnv -Path (Join-Path $repoRoot '.env')
foreach ($n in @('WSA_APP_PASSWORD', 'WSA_PROVISIONER_PASSWORD', 'WSA_PG_ADMIN_PASSWORD')) {
    Add-Secret ([Environment]::GetEnvironmentVariable($n))
}
if ([string]::IsNullOrEmpty($env:WSA_APP_PASSWORD)) {
    Write-Host 'WSA-SELFTEST-10: missing variable WSA_APP_PASSWORD. Copy .env.example to .env and set it, or set it in the environment.'
    exit 10
}

# The native test assembly must exist before the managed test starts it in a child process.
& pwsh -NoProfile -File (Join-Path $repoRoot 'build\build.ps1') -Configuration Debug
if ($LASTEXITCODE -ne 0) {
    Write-Host 'WSA-SELFTEST-1: the Debug build failed.'
    exit 1
}

$outDir = Join-Path $repoRoot 'out\Debug'
$vstest = (Find-VsToolingPath).VsTest
if (-not $vstest) {
    Write-Host 'WSA-SELFTEST-1: vstest.console.exe was not found.'
    exit 1
}

$outputDir = Split-Path -Parent $output
if ($outputDir -and -not (Test-Path -LiteralPath $outputDir)) { New-Item -ItemType Directory -Path $outputDir -Force | Out-Null }

# The repository path is replaced so that committed evidence holds no local folder names.
& $vstest (Join-Path $outDir 'Workshop.Data.Tests.dll') /Platform:x86 "/TestAdapterPath:$outDir" `
    '/TestCaseFilter:FullyQualifiedName=Workshop.Data.Tests.Proof.DualPathProofTests.Proof_BothPathsReadSameRow_PrintsMatch' `
    '/Logger:console;verbosity=detailed' 2>&1 |
    ForEach-Object { (Protect-Text "$_").Replace($repoRoot, '<repo>', [StringComparison]::OrdinalIgnoreCase) } |
    Tee-Object -FilePath $output -Encoding utf8NoBOM |
    Tee-Object -Variable lines
$code = $LASTEXITCODE

# MISMATCH also contains MATCH, so only a whole line counts.
if ($code -ne 0 -or -not ($lines -cmatch '^\s*MATCH\s*$')) {
    Write-Host 'WSA-SELFTEST-1: the self-test did not print MATCH.'
    exit 1
}
exit 0
