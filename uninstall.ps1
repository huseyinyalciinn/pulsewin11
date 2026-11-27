$ErrorActionPreference = "SilentlyContinue"
Stop-Process -Name "PulseWin11" -Force
Remove-ItemProperty -Path "HKCU:\Software\Microsoft\Windows\CurrentVersion\Run" -Name "PulseWin11_Autopilot"
Remove-Item -Force (Join-Path ([Environment]::GetFolderPath("Desktop")) "PulseWin11.lnk")
Remove-Item -Force (Join-Path ([Environment]::GetFolderPath("StartMenu")) "Programs\PulseWin11.lnk")
Remove-Item -Recurse -Force (Join-Path $env:LOCALAPPDATA "Programs\PulseWin11")
Write-Host "PulseWin11 uninstalled cleanly."
