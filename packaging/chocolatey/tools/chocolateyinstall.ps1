$ErrorActionPreference = 'Stop'
$toolsDir = "$(Split-Path -Parent $MyInvocation.MyCommand.Definition)"
$exePath  = Join-Path $toolsDir 'PulseWin11.exe'

Get-ChocolateyWebFile `
  -PackageName    $env:ChocolateyPackageName `
  -FileFullPath   $exePath `
  -Url64bit       'https://github.com/huseyinyalciinn/pulsewin11/releases/download/v2.4.2/PulseWin11.exe' `
  -Checksum64     '6feb22fbc5ee07112ab010d3bf89e1839df98ea6cbca7e441936ca86b94fb432' `
  -ChecksumType64 'sha256'
