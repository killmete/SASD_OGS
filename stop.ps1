# stop.ps1 - stops the GameStore API (port 5080) and Web UI (port 5090) started from this repository.
# Only processes whose program file lies inside this repository are stopped, so nothing else is touched.
# Trailing '\' so a sibling folder such as ...\SASD_OGS_old does not match too.
$root = $PSScriptRoot.TrimEnd('\') + '\'
$stopped = 0
foreach ($port in 5080, 5090) {
    $owners = Get-NetTCPConnection -LocalPort $port -State Listen -ErrorAction SilentlyContinue |
        Select-Object -ExpandProperty OwningProcess -Unique
    foreach ($id in $owners) {
        $process = Get-Process -Id $id -ErrorAction SilentlyContinue
        if ($process -and $process.Path -and $process.Path.StartsWith($root, [StringComparison]::OrdinalIgnoreCase)) {
            Stop-Process -Id $id -Force
            Write-Host "Stopped $($process.ProcessName) (PID $id) on port $port"
            $stopped++
        } elseif ($process) {
            Write-Host "Port $port is used by $($process.ProcessName) (PID $id), which is not from this repository: left running."
        }
    }
}
if ($stopped -eq 0) { Write-Host 'Nothing from GameStore was running.' }
