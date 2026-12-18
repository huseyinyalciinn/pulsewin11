param(
    [string]$OutputDir = ""
)

$ErrorActionPreference = "Stop"
$projDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$srcDir = Join-Path $projDir "src"
$targetDir = if ([string]::IsNullOrWhiteSpace($OutputDir)) { $projDir } else { $OutputDir }
if (-not (Test-Path $targetDir)) {
    New-Item -ItemType Directory -Path $targetDir -Force | Out-Null
}
$targetDir = (Resolve-Path $targetDir).Path
$outExe = Join-Path $targetDir "PulseWin11.exe"
$icoPath = Join-Path $targetDir "pulse.ico"

# 1. Generate clean custom 64x64 app icon
Add-Type -AssemblyName System.Drawing
$bmp = New-Object System.Drawing.Bitmap(64, 64)
$g = [System.Drawing.Graphics]::FromImage($bmp)
$g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
$bgBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, 15, 22, 38))
$g.FillEllipse($bgBrush, 2, 2, 60, 60)
$penBorder = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(255, 56, 189, 248), 3)
$g.DrawEllipse($penBorder, 3, 3, 58, 58)
$pts = @(
    (New-Object System.Drawing.Point(36, 10)),
    (New-Object System.Drawing.Point(18, 35)),
    (New-Object System.Drawing.Point(31, 35)),
    (New-Object System.Drawing.Point(26, 54)),
    (New-Object System.Drawing.Point(46, 28)),
    (New-Object System.Drawing.Point(33, 28))
)
$boltBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, 56, 189, 248))
$g.FillPolygon($boltBrush, $pts)
$g.Dispose()

$hIcon = $bmp.GetHicon()
$icon = [System.Drawing.Icon]::FromHandle($hIcon)
$fs = New-Object System.IO.FileStream($icoPath, [System.IO.FileMode]::Create)
$icon.Save($fs)
$fs.Close()
$bmp.Dispose()

# 2. Compile single standalone native x64 WPF + Tray executable
$fwDir = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319"
$wpfDir = Join-Path $fwDir "WPF"
$csc = Join-Path $fwDir "csc.exe"

$csFiles = Get-ChildItem -Path $srcDir -Filter "*.cs" | ForEach-Object { $_.FullName }

$argsList = @(
    "/nologo",
    "/optimize+",
    "/platform:x64",
    "/target:winexe",
    "/win32icon:`"$icoPath`"",
    "/out:`"$outExe`"",
    "/r:`"$wpfDir\PresentationFramework.dll`"",
    "/r:`"$wpfDir\PresentationCore.dll`"",
    "/r:`"$wpfDir\WindowsBase.dll`"",
    "/r:`"$fwDir\System.Xaml.dll`"",
    "/r:`"$fwDir\System.dll`"",
    "/r:`"$fwDir\System.Core.dll`"",
    "/r:`"$fwDir\System.Drawing.dll`"",
    "/r:`"$fwDir\System.Windows.Forms.dll`"",
    "/r:`"$fwDir\System.Security.dll`"",
    "/r:`"$fwDir\System.ServiceProcess.dll`"",
    "/r:`"$fwDir\System.Web.Extensions.dll`""
) + ($csFiles | ForEach-Object { "`"$_`"" })

Write-Host "Compiling PulseWin11..."
& $csc $argsList
if ($LASTEXITCODE -ne 0) {
    throw "Compilation failed with exit code $LASTEXITCODE"
}

$fi = Get-Item $outExe
Write-Host ("SUCCESS: Built standalone " + $fi.FullName + " (" + [math]::Round($fi.Length / 1KB, 1) + " KB)")
