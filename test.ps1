$ErrorActionPreference = "Stop"

$projDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$srcDir = Join-Path $projDir "src"
$testFile = Join-Path $projDir "tests\PulseWin11.Tests.cs"
if (-not (Test-Path $testFile)) {
    throw "Test file not found: $testFile"
}

$fwDir = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319"
$wpfDir = Join-Path $fwDir "WPF"
$csc = Join-Path $fwDir "csc.exe"

$tempBuildDir = Join-Path ([System.IO.Path]::GetTempPath()) ("pw11_test_build_" + [guid]::NewGuid().ToString("N"))
New-Item -ItemType Directory -Path $tempBuildDir -Force | Out-Null
$testExe = Join-Path $tempBuildDir "PulseWin11.Tests.exe"

try {
    $csFiles = @(Get-ChildItem -Path $srcDir -Filter "*.cs" | ForEach-Object { $_.FullName }) + @($testFile)

    $argsList = @(
        "/nologo",
        "/optimize+",
        "/warnaserror+",
        "/platform:x64",
        "/target:exe",
        "/main:PulseWin11.Tests.TestRunner",
        "/out:`"$testExe`"",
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

    Write-Host "Compiling PulseWin11 unit tests (C# 5.0 /warnaserror+)..."
    & $csc $argsList
    if ($LASTEXITCODE -ne 0) {
        throw "Unit test compilation failed with exit code $LASTEXITCODE"
    }

    Write-Host "Running PulseWin11 unit tests..."
    & $testExe
    $exitCode = $LASTEXITCODE
    if ($exitCode -ne 0) {
        throw "Unit tests failed with exit code $exitCode"
    }
    Write-Host "ALL UNIT TESTS PASSED."
}
finally {
    if (Test-Path $tempBuildDir) {
        Remove-Item -Path $tempBuildDir -Recurse -Force -ErrorAction SilentlyContinue
    }
}
