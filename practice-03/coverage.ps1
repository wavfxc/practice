# Prints line coverage per assembly from the newest coverlet report
# (TestResults\<guid>\coverage.cobertura.xml) and checks the threshold for PartA.Core.
# Usage (from the solution folder):
#   dotnet test --collect:"XPlat Code Coverage"
#   powershell -ExecutionPolicy Bypass -File coverage.ps1
#   powershell -ExecutionPolicy Bypass -File coverage.ps1 -Path . -Assembly PartA.Core -Threshold 70
# (ASCII only in this file: Windows PowerShell 5.1 reads BOM-less files as ANSI.)
param(
    [string]$Path = '.',
    [string]$Assembly = 'PartA.Core',
    [double]$Threshold = 70
)

$report = Get-ChildItem -Path $Path -Recurse -Filter 'coverage.cobertura.xml' -ErrorAction SilentlyContinue |
          Sort-Object LastWriteTime -Descending | Select-Object -First 1
if ($null -eq $report) {
    Write-Host 'coverage.cobertura.xml not found. Run: dotnet test --collect:"XPlat Code Coverage"' -ForegroundColor Red
    exit 2
}

[xml]$xml = Get-Content -LiteralPath $report.FullName -Raw
Write-Host "Report: $($report.FullName)"
Write-Host ("{0,-20} {1,8} {2,14}" -f 'Assembly', 'Lines', 'Covered/Total')

$target = $null
foreach ($package in $xml.coverage.packages.package) {
    $total = 0
    $covered = 0
    foreach ($line in $package.SelectNodes('.//class/lines/line')) {
        $total++
        if ([int]$line.hits -gt 0) { $covered++ }
    }
    $percent = if ($total -gt 0) { 100.0 * $covered / $total } else { 0.0 }
    Write-Host ("{0,-20} {1,7:N1}% {2,14}" -f $package.name, $percent, "$covered/$total")
    if ($package.name -eq $Assembly) { $target = $percent }
}

if ($null -eq $target) {
    Write-Host "Assembly $Assembly is not in the report" -ForegroundColor Red
    exit 2
}
if ($target -lt $Threshold) {
    Write-Host ("{0}: {1:N1}% < {2}%" -f $Assembly, $target, $Threshold) -ForegroundColor Red
    exit 1
}
Write-Host ("{0}: {1:N1}% >= {2}%  OK" -f $Assembly, $target, $Threshold) -ForegroundColor Green
