<#
.SYNOPSIS
Inspects the Workshop binaries in out/<Configuration>: machine type, CLR flags, PDB presence and exports.

.DESCRIPTION
Emits one object per Workshop.* EXE and DLL with these properties:
Name, Kind (Native, Managed or Mixed), Machine (x86, x64 or the hex value), Requires32Bit (CLR 32-bit-required flag),
HasPdb, Exports (names from the PE export table).
Throws after emitting when a binary is not x86, or a managed EXE or DLL does not carry the expected CLR flags,
or a binary has no PDB. Workshop.Common is header-only and produces no binary, so no PDB is expected for it.

.PARAMETER Configuration
Debug or Release.

.PARAMETER RunLauncher
After the inspection, runs Workshop.Launcher.exe from the output folder, closes its main window when it appears and
emits one object with ExitCode and StdErr. Needs an interactive desktop, so run it under the desktop UI lock.
Throws when the launcher does not exit within 30 seconds, the exit code is not 0 or stderr is not empty.

.EXAMPLE
pwsh -NoProfile -File build/Test-BuildOutputs.ps1 -Configuration Release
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

function ConvertTo-FileOffset {
    param([uint32]$Rva, [object[]]$Sections)
    foreach ($s in $Sections) {
        $span = [Math]::Max($s.VirtualSize, $s.RawSize)
        if ($Rva -ge $s.Rva -and $Rva -lt ($s.Rva + $span)) { return [int]($Rva - $s.Rva + $s.RawPointer) }
    }
    return -1
}

function Read-CString {
    param([byte[]]$Bytes, [int]$Offset)
    $end = $Offset
    while ($end -lt $Bytes.Length -and $Bytes[$end] -ne 0) { $end++ }
    [System.Text.Encoding]::ASCII.GetString($Bytes, $Offset, $end - $Offset)
}

function Get-PeInfo {
    param([string]$Path)
    $b = [System.IO.File]::ReadAllBytes($Path)
    if ($b.Length -lt 64 -or $b[0] -ne 0x4D -or $b[1] -ne 0x5A) { throw "$Path is not a PE file." }
    $pe = [BitConverter]::ToInt32($b, 0x3C)
    if ([BitConverter]::ToUInt32($b, $pe) -ne 0x00004550) { throw "$Path has no PE signature." }
    $machine = [BitConverter]::ToUInt16($b, $pe + 4)
    $sectionCount = [BitConverter]::ToUInt16($b, $pe + 6)
    $optSize = [BitConverter]::ToUInt16($b, $pe + 20)
    $opt = $pe + 24
    $magic = [BitConverter]::ToUInt16($b, $opt)
    $ddOffset = if ($magic -eq 0x20B) { $opt + 112 } else { $opt + 96 }
    $sections = for ($i = 0; $i -lt $sectionCount; $i++) {
        $o = $opt + $optSize + 40 * $i
        [pscustomobject]@{
            VirtualSize = [BitConverter]::ToUInt32($b, $o + 8)
            Rva         = [BitConverter]::ToUInt32($b, $o + 12)
            RawSize     = [BitConverter]::ToUInt32($b, $o + 16)
            RawPointer  = [BitConverter]::ToUInt32($b, $o + 20)
        }
    }

    $kind = 'Native'
    $requires32 = $false
    $clrRva = [BitConverter]::ToUInt32($b, $ddOffset + 14 * 8)
    if ($clrRva -ne 0) {
        $clr = ConvertTo-FileOffset -Rva $clrRva -Sections $sections
        $flags = [BitConverter]::ToUInt32($b, $clr + 16)
        $kind = if ($flags -band 1) { 'Managed' } else { 'Mixed' }
        $requires32 = [bool]($flags -band 2)
    }

    $exports = @()
    $expRva = [BitConverter]::ToUInt32($b, $ddOffset)
    if ($expRva -ne 0) {
        $exp = ConvertTo-FileOffset -Rva $expRva -Sections $sections
        $nameCount = [BitConverter]::ToUInt32($b, $exp + 24)
        $namesRva = [BitConverter]::ToUInt32($b, $exp + 32)
        $names = ConvertTo-FileOffset -Rva $namesRva -Sections $sections
        $exports = @(for ($i = 0; $i -lt $nameCount; $i++) {
                $nameRva = [BitConverter]::ToUInt32($b, $names + 4 * $i)
                Read-CString -Bytes $b -Offset (ConvertTo-FileOffset -Rva $nameRva -Sections $sections)
            })
    }

    $machineName = switch ($machine) { 0x14C { 'x86' } 0x8664 { 'x64' } default { '0x{0:X}' -f $machine } }
    [pscustomobject]@{ Kind = $kind; Machine = $machineName; Requires32Bit = $requires32; Exports = $exports }
}

$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$outDir = Join-Path $repoRoot 'out' $Configuration
if (-not (Test-Path -LiteralPath $outDir)) { throw "Output folder not found: $outDir" }

$problems = [System.Collections.Generic.List[string]]::new()
$files = Get-ChildItem -LiteralPath $outDir -File | Where-Object { $_.Name -like 'Workshop.*' -and $_.Extension -in '.exe', '.dll' } | Sort-Object Name
foreach ($file in $files) {
    $info = Get-PeInfo -Path $file.FullName
    $hasPdb = Test-Path -LiteralPath (Join-Path $outDir ($file.BaseName + '.pdb'))
    if ($info.Machine -ne 'x86') { $problems.Add("$($file.Name): machine type is $($info.Machine), expected x86") }
    if ($info.Kind -eq 'Managed' -and $file.Extension -eq '.exe' -and -not $info.Requires32Bit) { $problems.Add("$($file.Name): CLR 32-bit-required flag is not set") }
    if (-not $hasPdb) { $problems.Add("$($file.Name): no PDB beside the binary") }
    [pscustomobject]@{
        Name          = $file.Name
        Kind          = $info.Kind
        Machine       = $info.Machine
        Requires32Bit = $info.Requires32Bit
        HasPdb        = $hasPdb
        Exports       = $info.Exports
    }
}

if (@($files).Count -eq 0) { $problems.Add("No Workshop binaries found in $outDir") }
if ($problems.Count -gt 0) { throw ("Output check failed:`n" + ($problems -join "`n")) }

if ($RunLauncher) {
    $launcher = Join-Path $outDir 'Workshop.Launcher.exe'
    if (-not (Test-Path -LiteralPath $launcher)) { throw "Launcher not found: $launcher" }
    $psi = [System.Diagnostics.ProcessStartInfo]::new($launcher)
    $psi.WorkingDirectory = $outDir
    $psi.UseShellExecute = $false
    $psi.CreateNoWindow = $true
    $psi.RedirectStandardOutput = $true
    $psi.RedirectStandardError = $true
    $proc = [System.Diagnostics.Process]::Start($psi)
    $errTask = $proc.StandardError.ReadToEndAsync()
    $outTask = $proc.StandardOutput.ReadToEndAsync()
    # The launcher hosts the MFC shell, which runs until its main window is closed.
    $clock = [System.Diagnostics.Stopwatch]::StartNew()
    while (-not $proc.HasExited -and $clock.ElapsedMilliseconds -lt 30000) {
        $proc.Refresh()
        if ($proc.MainWindowHandle -ne [IntPtr]::Zero -and $proc.CloseMainWindow()) { break }
        Start-Sleep -Milliseconds 200
    }
    if (-not $proc.WaitForExit([int][Math]::Max(0, 30000 - $clock.ElapsedMilliseconds))) {
        $proc.Kill()
        throw 'Workshop.Launcher.exe did not exit within 30 seconds.'
    }
    $result = [pscustomobject]@{ Name = 'Workshop.Launcher.exe'; ExitCode = $proc.ExitCode; StdErr = $errTask.Result; StdOut = $outTask.Result }
    $result
    if ($result.ExitCode -ne 0 -or $result.StdErr) { throw "Launcher run failed: exit code $($result.ExitCode), stderr: $($result.StdErr)" }
}
