param(
    [string]$OutputDir = (Join-Path $env:TEMP "pulse-msix"),
    [string]$IdentityName = "HuseyinDev.PulseWin11",
    [string]$Publisher = "CN=8BBAD36F-67B2-4421-AC39-94E1AFC017D7",
    [string]$PublisherDisplayName = "HuseyinDev",
    [string]$Version = "2.4.3.0",
    [ValidateSet("SystemUtility", "Standard")]
    [string]$CapabilityMode = "SystemUtility"
)

$ErrorActionPreference = "Stop"
$RepoRoot = Resolve-Path (Join-Path $PSScriptRoot "..\..")
$LayoutDir = Join-Path $OutputDir "msix-layout"
$AssetsDir = Join-Path $LayoutDir "Assets"

New-Item -ItemType Directory -Force -Path $AssetsDir | Out-Null

Write-Host "1/3 Building standalone PulseWin11.exe into $LayoutDir ..."
& (Join-Path $RepoRoot "build.ps1") -OutputDir $LayoutDir
if ($LASTEXITCODE -ne 0) { throw "build.ps1 failed with exit code $LASTEXITCODE" }

Write-Host "2/3 Generating Store PNG assets (44x44, 50x50, 150x150, 310x150, 310x310)..."
Add-Type -AssemblyName System.Drawing
$sizes = @(
    @{ Name = "Square44x44Logo.png"; W = 44; H = 44 },
    @{ Name = "StoreLogo.png"; W = 50; H = 50 },
    @{ Name = "Square150x150Logo.png"; W = 150; H = 150 },
    @{ Name = "Wide310x150Logo.png"; W = 310; H = 150 },
    @{ Name = "Square310x310Logo.png"; W = 310; H = 310 }
)
foreach ($s in $sizes) {
    $bmp = New-Object System.Drawing.Bitmap($s.W, $s.H)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $g.Clear([System.Drawing.Color]::FromArgb(255, 15, 23, 42))
    $minDim = [Math]::Min($s.W, $s.H)
    $pen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(255, 56, 189, 248), [Math]::Max(2, [int]($minDim / 12)))
    $cx = [int]($s.W / 2); $cy = [int]($s.H / 2)
    $span = [int]($minDim * 0.56)
    $x0 = $cx - [int]($span / 2)
    $x1 = $x0 + [int]($span * 0.28)
    $x2 = $x0 + [int]($span * 0.42); $y2 = $cy - [int]($minDim * 0.24)
    $x3 = $x0 + [int]($span * 0.60); $y3 = $cy + [int]($minDim * 0.24)
    $x4 = $x0 + [int]($span * 0.74)
    $x5 = $x0 + $span
    $pts = [System.Drawing.Point[]]@(
        (New-Object System.Drawing.Point($x0, $cy)),
        (New-Object System.Drawing.Point($x1, $cy)),
        (New-Object System.Drawing.Point($x2, $y2)),
        (New-Object System.Drawing.Point($x3, $y3)),
        (New-Object System.Drawing.Point($x4, $cy)),
        (New-Object System.Drawing.Point($x5, $cy))
    )
    $g.DrawLines($pen, $pts)
    $g.Dispose(); $pen.Dispose()
    $bmp.Save((Join-Path $AssetsDir $s.Name), [System.Drawing.Imaging.ImageFormat]::Png)
    $bmp.Dispose()
}

$manifest = Get-Content (Join-Path $PSScriptRoot "AppxManifest.xml") -Raw
$manifest = $manifest.Replace('Name="HuseyinDev.PulseWin11"', "Name=`"$IdentityName`"")
$manifest = $manifest.Replace('Publisher="CN=8BBAD36F-67B2-4421-AC39-94E1AFC017D7"', "Publisher=`"$Publisher`"")
$manifest = $manifest.Replace('<PublisherDisplayName>HuseyinDev</PublisherDisplayName>', "<PublisherDisplayName>$PublisherDisplayName</PublisherDisplayName>")
$manifest = $manifest -replace '(?<=\s)Version="[0-9]+\.[0-9]+\.[0-9]+\.[0-9]+"', "Version=`"$Version`""

if ($CapabilityMode -eq "Standard") {
    $manifest = $manifest -replace '\s*<desktop6:RegistryWriteVirtualization>disabled</desktop6:RegistryWriteVirtualization>', ''
    $manifest = $manifest -replace '\s*<desktop6:FileSystemWriteVirtualization>disabled</desktop6:FileSystemWriteVirtualization>', ''
    $manifest = $manifest -replace '\s*<rescap:Capability Name="allowElevation" />', ''
    $manifest = $manifest -replace '\s*<rescap:Capability Name="unvirtualizedResources" />', ''
}

[System.IO.File]::WriteAllText((Join-Path $LayoutDir "AppxManifest.xml"), $manifest, (New-Object System.Text.UTF8Encoding($false)))

Write-Host "3/3 Checking for Windows SDK makeappx.exe ..."
$makeappx = Get-ChildItem "C:\Program Files (x86)\Windows Kits\10\bin\*\x64\makeappx.exe" -ErrorAction SilentlyContinue | Sort-Object FullName -Descending | Select-Object -First 1
if ($makeappx) {
    $suffix = if ($CapabilityMode -eq "Standard") { "-standard" } else { "" }
    $msixPath = Join-Path $OutputDir "PulseWin11-$Version$suffix.msix"
    & $makeappx.FullName pack /d $LayoutDir /p $msixPath /o
    if ($LASTEXITCODE -ne 0) { throw "makeappx failed with exit code $LASTEXITCODE" }
    Write-Host "SUCCESS: Packed MSIX at $msixPath"
} else {
    Write-Host "INFO: makeappx.exe not installed on this machine; verified MSIX layout ($CapabilityMode) is ready at $LayoutDir"
}
