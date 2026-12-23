# Compares C and C# programs byte by byte on every NN.in in a folder.
# If NN.args exists, its words are added after the input file for both programs.
# -Native adds --native to the C# program (C# calls the C core from core.dll).
# Usage:
#   powershell -ExecutionPolicy Bypass -File compare.ps1 -CExe ..\core-c\calc.exe `
#       -CsExe .\PartA.Cli\bin\Debug\net10.0\calc.exe -Dir ..\core-c\examples
# (ASCII only in this file: Windows PowerShell 5.1 reads BOM-less files as ANSI.)
param(
    [Parameter(Mandatory = $true)][string]$CExe,
    [Parameter(Mandatory = $true)][string]$CsExe,
    [Parameter(Mandatory = $true)][string]$Dir,
    [switch]$Native
)

function Invoke-Capture([string]$exe, [string[]]$argList) {
    $psi = New-Object System.Diagnostics.ProcessStartInfo
    $psi.FileName = $exe
    $psi.Arguments = ($argList | ForEach-Object { '"' + $_ + '"' }) -join ' '
    $psi.UseShellExecute = $false
    $psi.RedirectStandardOutput = $true
    $psi.RedirectStandardError = $true
    $p = [System.Diagnostics.Process]::Start($psi)
    $errTask = $p.StandardError.ReadToEndAsync()     # read stderr in parallel: no deadlock
    $ms = New-Object System.IO.MemoryStream
    $p.StandardOutput.BaseStream.CopyTo($ms)          # raw bytes, no console decoding
    $p.WaitForExit()
    $null = $errTask.Result
    return @{ Bytes = $ms.ToArray(); Code = $p.ExitCode }
}

function First-Difference([byte[]]$a, [byte[]]$b) {
    $latin1 = [System.Text.Encoding]::GetEncoding(28591)
    $la = $latin1.GetString($a) -split "`n"
    $lb = $latin1.GetString($b) -split "`n"
    $n = [Math]::Max($la.Count, $lb.Count)
    for ($i = 0; $i -lt $n; $i++) {
        $x = if ($i -lt $la.Count) { $la[$i] } else { '<no line>' }
        $y = if ($i -lt $lb.Count) { $lb[$i] } else { '<no line>' }
        if ($x -cne $y) { return "  line $($i + 1):`n    C : $x`n    C#: $y" }
    }
    return "  outputs differ only in bytes (line endings?)"
}

$cPath = (Resolve-Path $CExe).Path
$csPath = (Resolve-Path $CsExe).Path
$pass = 0
$total = 0

foreach ($inFile in (Get-ChildItem -Path $Dir -Filter '*.in' | Sort-Object Name)) {
    $base = Join-Path $inFile.DirectoryName $inFile.BaseName
    $argList = @($inFile.FullName)
    if (Test-Path "$base.args") {
        $raw = (Get-Content "$base.args" -Raw).Trim()
        if ($raw.Length -gt 0) { $argList += ($raw -split '\s+') }
    }
    $csArgs = $argList
    if ($Native) { $csArgs = $argList + @('--native') }

    $c = Invoke-Capture $cPath $argList
    $cs = Invoke-Capture $csPath $csArgs
    $total++
    $same = ($c.Code -eq $cs.Code) -and ($c.Bytes.Length -eq $cs.Bytes.Length)
    if ($same) {
        for ($i = 0; $i -lt $c.Bytes.Length; $i++) {
            if ($c.Bytes[$i] -ne $cs.Bytes[$i]) { $same = $false; break }
        }
    }
    if ($same) {
        $pass++
        Write-Host "OK    $($inFile.Name)" -ForegroundColor Green
    } else {
        Write-Host "DIFF  $($inFile.Name)   exit code C=$($c.Code) C#=$($cs.Code)" -ForegroundColor Red
        Write-Host (First-Difference $c.Bytes $cs.Bytes)
    }
}

Write-Host "SAME $pass/$total"
if ($pass -ne $total) { exit 1 }
