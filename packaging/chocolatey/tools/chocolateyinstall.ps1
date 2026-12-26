$ErrorActionPreference = 'Stop'
$toolsDir = "$(Split-Path -Parent $MyInvocation.MyCommand.Definition)"
$exePath  = Join-Path $toolsDir 'PulseWin11.exe'

Get-ChocolateyWebFile `
  -PackageName    $env:ChocolateyPackageName `
  -FileFullPath   $exePath `
  -Url64bit       'https://github.com/huseyinyalciinn/pulsewin11/releases/download/v2.4.3/PulseWin11.exe' `
  -Checksum64     'fe953824128fd91e6ab55b29d6d432b5113d50b996a8257276206ce3f1f00e32' `
  -ChecksumType64 'sha256'
