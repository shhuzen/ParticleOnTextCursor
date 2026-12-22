$ErrorActionPreference = "Stop"

$repoRoot = Split-Path -Parent $MyInvocation.MyCommand.Path
$slnPath = Join-Path $repoRoot "ParticleOnTextCursor.sln"
$msbuild = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\MSBuild.exe"
$releaseDir = Join-Path $repoRoot "ParticleOnTextCursor\bin\Release"
$installDir = Join-Path $env:LOCALAPPDATA "Programs\ParticleOnTextCursor"
$targetExe = Join-Path $installDir "ParticleOnTextCursor.exe"

Write-Host "1. Stopping existing ParticleOnTextCursor process if running..."
Get-Process -Name "ParticleOnTextCursor" -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue
Start-Sleep -Milliseconds 300

Write-Host "2. Building Release..."
& $msbuild $slnPath /p:Configuration=Release /t:Rebuild /v:minimal
if ($LASTEXITCODE -ne 0) {
    throw "MSBuild failed with exit code $LASTEXITCODE"
}

Write-Host "3. Installing to $installDir..."
New-Item -ItemType Directory -Force -Path $installDir | Out-Null
Copy-Item (Join-Path $releaseDir "ParticleOnTextCursor.exe") $targetExe -Force
if (Test-Path (Join-Path $releaseDir "ParticleOnTextCursor.exe.config")) {
    Copy-Item (Join-Path $releaseDir "ParticleOnTextCursor.exe.config") (Join-Path $installDir "ParticleOnTextCursor.exe.config") -Force
}

Write-Host "4. Creating Start Menu shortcut..."
$startMenuDir = Join-Path $env:APPDATA "Microsoft\Windows\Start Menu\Programs"
$shortcutPath = Join-Path $startMenuDir "ParticleOnTextCursor.lnk"
$wsh = New-Object -ComObject WScript.Shell
$sc = $wsh.CreateShortcut($shortcutPath)
$sc.TargetPath = $targetExe
$sc.WorkingDirectory = $installDir
$sc.Description = "Particle effects, XP levels and Combo Counter on text cursor"
$sc.Save()

Write-Host "5. Starting ParticleOnTextCursor via explorer.exe..."
$tmpLnk = Join-Path $env:TEMP "launch_particle_settings.lnk"
$sc2 = $wsh.CreateShortcut($tmpLnk)
$sc2.TargetPath = $targetExe
$sc2.Arguments = "--settings"
$sc2.WorkingDirectory = $installDir
$sc2.Save()
Start-Process "explorer.exe" -ArgumentList "`"$tmpLnk`""
Start-Sleep -Seconds 2
Remove-Item $tmpLnk -Force -ErrorAction SilentlyContinue
Write-Host "Done! Installed to: $targetExe"
