$ErrorActionPreference = "Stop"
$srcDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$exeSrc = Join-Path $srcDir "PulseWin11.exe"
$icoSrc = Join-Path $srcDir "pulse.ico"

if (-not (Test-Path $exeSrc)) {
    & (Join-Path $srcDir "build.ps1")
}

$installDir = Join-Path $env:LOCALAPPDATA "Programs\PulseWin11"
New-Item -ItemType Directory -Force -Path $installDir | Out-Null

$installedExe = Join-Path $installDir "PulseWin11.exe"
$installedIco = Join-Path $installDir "pulse.ico"
Copy-Item -Force $exeSrc $installedExe
if (Test-Path $icoSrc) { Copy-Item -Force $icoSrc $installedIco }

# Create Start Menu & Desktop Shortcuts
$wsh = New-Object -ComObject WScript.Shell

$startMenuDir = [Environment]::GetFolderPath("StartMenu")
$programsDir = Join-Path $startMenuDir "Programs"
$startShortcut = $wsh.CreateShortcut((Join-Path $programsDir "PulseWin11.lnk"))
$startShortcut.TargetPath = $installedExe
$startShortcut.WorkingDirectory = $installDir
$startShortcut.Description = "PulseWin11 v2.0 — Otonom Sistem Denetim, Termal Güç & Hızlandırma Merkezi"
if (Test-Path $installedIco) { $startShortcut.IconLocation = $installedIco }
$startShortcut.Save()

$desktopDir = [Environment]::GetFolderPath("Desktop")
$deskShortcut = $wsh.CreateShortcut((Join-Path $desktopDir "PulseWin11.lnk"))
$deskShortcut.TargetPath = $installedExe
$deskShortcut.WorkingDirectory = $installDir
$deskShortcut.Description = "PulseWin11 v2.0 — Otonom Sistem Denetim, Termal Güç & Hızlandırma Merkezi"
if (Test-Path $installedIco) { $deskShortcut.IconLocation = $installedIco }
$deskShortcut.Save()

# Enable Autonomous System Tray Guard at Windows Login
$runKey = "HKCU:\Software\Microsoft\Windows\CurrentVersion\Run"
Set-ItemProperty -Path $runKey -Name "PulseWin11_Autopilot" -Value "`"$installedExe`" --tray"

Write-Host "INSTALLED OK -> $installedExe"
Write-Host "Shortcuts created on Desktop & Start Menu; Autonomous Tray Guard enabled."
