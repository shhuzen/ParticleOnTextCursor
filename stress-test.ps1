$ErrorActionPreference = "Stop"

$repoRoot = Split-Path -Parent $MyInvocation.MyCommand.Path
$exe = Join-Path $repoRoot "ParticleOnTextCursor\bin\Release\ParticleOnTextCursor.exe"
$installedExe = Join-Path $env:LOCALAPPDATA "Programs\ParticleOnTextCursor\ParticleOnTextCursor.exe"

if (-not (Test-Path $exe) -and (Test-Path $installedExe)) {
    $exe = $installedExe
}
if (-not (Test-Path $exe)) {
    throw "ParticleOnTextCursor.exe not found. Run .\install.ps1 first."
}

Write-Host "=== 1. Stress Benchmark (5s, 16 keys/sec + firework) ==="
$report = Join-Path $env:TEMP "particle_benchmark.txt"
Remove-Item $report -Force -ErrorAction SilentlyContinue
$p = Start-Process -FilePath $exe -ArgumentList "--benchmark" -PassThru
$p.WaitForExit(15000) | Out-Null
if (Test-Path $report) {
    Get-Content $report
} else {
    Write-Warning "Benchmark report not found!"
}

Write-Host ""
Write-Host "=== 2. Idle Check (3s on running instance) ==="
$running = Get-Process -Name "ParticleOnTextCursor" -ErrorAction SilentlyContinue | Select-Object -First 1
if (-not $running) {
    Write-Host "No background ParticleOnTextCursor instance is currently running."
    exit 0
}

$cpu1 = $running.TotalProcessorTime.TotalMilliseconds
Start-Sleep -Seconds 3
$running2 = Get-Process -Id $running.Id -ErrorAction SilentlyContinue
if ($running2) {
    $cpu2 = $running2.TotalProcessorTime.TotalMilliseconds
    $deltaMs = [math]::Round($cpu2 - $cpu1, 2)
    $cpuPct = [math]::Round(($deltaMs / 3000.0) * 100.0 / [Environment]::ProcessorCount, 3)
    $privMb = [math]::Round($running2.PrivateMemorySize64 / 1MB, 1)
    $wsMb = [math]::Round($running2.WorkingSet64 / 1MB, 1)
    Write-Host "PID=$($running2.Id) | Idle 3s CPU delta: $deltaMs ms (~$cpuPct%) | Private RAM: $privMb MB (WS: $wsMb MB) | Handles: $($running2.HandleCount)"
}
