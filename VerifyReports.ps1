#requires -Version 7.0
$ErrorActionPreference = 'Stop'
$rows = Import-Csv "$PSScriptRoot\docs\measurements.csv"
foreach ($profile in @('Speed','Clear')) {
    $reports = @($rows | Where-Object Profile -eq $profile)
    $expected = if ($profile -eq 'Speed') { @(12,'640x368','1280x720',30.6,28,31) } else { @(11,'960x544','1920x1080',27,21.8,33.6) }
    if ($reports.Count -ne $expected[0]) { throw "Wrong sample count for $profile" }
    foreach ($row in $reports) {
        if ($row.Render -ne $expected[1] -or $row.Output -ne $expected[2] -or [int]$row.DrawsPerFrame -lt 2500 -or [int]$row.BudgetMiB -le 0) {
            throw "Unexpected measurement for $profile"
        }
    }
    $fps = @($reports | ForEach-Object { [double]$_.BaseFPS } | Sort-Object)
    $mid = [int][math]::Floor($fps.Count/2)
    $median = ($fps[$mid]+$fps[$fps.Count-1-$mid])/2
    if ($median -ne $expected[3] -or $fps[0] -ne $expected[4] -or $fps[-1] -ne $expected[5]) { throw "Wrong measurements for $profile" }
    Write-Host "$profile median $median FPS from $($reports.Count) reports"
}
