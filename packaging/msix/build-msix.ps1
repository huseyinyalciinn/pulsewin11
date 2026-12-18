param(
    [string]$OutputDir = (Join-Path $env:TEMP "pulse-msix"),
    [string]$Publisher = "CN=TEMP_LOCAL_DEV",
    [string]$Version = "2.4.2.0"
)

$ErrorActionPreference = "Stop"
$RepoRoot = Resolve-Path (Join-Path $PSScriptRoot "..\..")
$LayoutDir = Join-Path $OutputDir "msix-layout"
$AssetsDir = Join-Path $LayoutDir "Assets"

New-Item -ItemType Directory -Force -Path $AssetsDir | Out-Null

Write-Host "1/3 Building standalone PulseWin11.exe into $LayoutDir ..."
& (Join-Path $RepoRoot "build.ps1") -OutputDir $LayoutDir
if ($LASTEXITCODE -ne 0) { throw "build.ps1 failed with exit code $LASTEXITCODE" }

Write-Host "2/3 Generating Store PNG assets (44x44, 50x50, 150x150)..."
Add-Type -AssemblyName System.Drawing
$sizes = @(
    @{ Name = "Square44x44Logo.png"; Size = 44 },
    @{ Name = "StoreLogo.png"; Size = 50 },
    @{ Name = "Square150x150Logo.png"; Size = 150 }
)
foreach ($s in $sizes) {
    $bmp = New-Object System.Drawing.Bitmap($s.Size, $s.Size)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $g.Clear([System.Drawing.Color]::FromArgb(255, 15, 23, 42))
    $pen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(255, 56, 189, 248), [Math]::Max(2, [int]($s.Size / 12)))
    $m = [int]($s.Size * 0.22)
    $mid = [int]($s.Size * 0.5)
    $pts = @(
        (New-Object System.Drawing.Point($m, $mid)),
        (New-Object System.Drawing.Point([int]($s.Size * 0.38), $mid)),
        (New-Object System.Drawing.Point([int]($s.Size * 0.46), [int]($s.Size * 0.26))),
        (New-Object System.Drawing.Point([int]($s.Size * 0.56), [int]($s.Size * 0.74))),
        (New-Object System.Drawing.Point([int]($s.Size * 0.64), $mid)),
        (New-Object System.Drawing.Point(($s.Size - $m), $mid))
    )
    $g.DrawLines($pen, $pts)
    $g.Dispose()
    $pen.Dispose()
    $bmp.Save((Join-Path $AssetsDir $s.Name), [System.Drawing.Imaging.ImageFormat]::Png)
    $bmp.Dispose()
}

$manifest = Get-Content (Join-Path $PSScriptRoot "AppxManifest.xml") -Raw
$manifest = $manifest.Replace('Publisher="CN=TEMP_LOCAL_DEV"', "Publisher=`"$Publisher`"")
$manifest = $manifest.Replace('Version="2.4.2.0"', "Version=`"$Version`"")
[System.IO.File]::WriteAllText((Join-Path $LayoutDir "AppxManifest.xml"), $manifest, (New-Object System.Text.UTF8Encoding($false)))

Write-Host "3/3 Checking for Windows SDK makeappx.exe ..."
$makeappx = Get-ChildItem "C:\Program Files (x86)\Windows Kits\10\bin\*\x64\makeappx.exe" -ErrorAction SilentlyContinue | Sort-Object FullName -Descending | Select-Object -First 1
if ($makeappx) {
    $msixPath = Join-Path $OutputDir "PulseWin11-$Version.msix"
    & $makeappx.FullName pack /d $LayoutDir /p $msixPath /o
    if ($LASTEXITCODE -ne 0) { throw "makeappx failed with exit code $LASTEXITCODE" }
    Write-Host "SUCCESS: Packed MSIX at $msixPath"
} else {
    Write-Host "INFO: makeappx.exe not installed on this machine; verified MSIX layout is ready at $LayoutDir"
}
