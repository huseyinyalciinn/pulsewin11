# Installs PulseWin11 for the current user. Starting it at every login is opt-in:
#   powershell -File .\install.ps1 -EnableAutostart
param(
    [switch]$EnableAutostart,
    [Parameter(DontShow)][string]$SandboxRoot
)

$ErrorActionPreference = 'Stop'
$isSandbox = $PSBoundParameters.ContainsKey('SandboxRoot')

function Get-PathAttributes {
    param([string]$Path)

    try {
        return [System.IO.File]::GetAttributes($Path)
    } catch [System.IO.FileNotFoundException], [System.IO.DirectoryNotFoundException] {
        return $null
    }
}

function Assert-SafeItem {
    param(
        [string]$Path,
        [bool]$Directory,
        [bool]$Required = $false
    )

    $attributes = Get-PathAttributes -Path $Path
    if ($null -eq $attributes) {
        if ($Required) { throw "Required path does not exist: $Path" }
        return
    }

    if (($attributes -band [System.IO.FileAttributes]::ReparsePoint) -ne 0) {
        throw "Reparse point rejected: $Path"
    }

    $isDirectory = (($attributes -band [System.IO.FileAttributes]::Directory) -ne 0)
    if ($isDirectory -ne $Directory) {
        throw "Unexpected filesystem item type: $Path"
    }
}

function Get-ValidatedSandboxRoot {
    param([string]$Root)

    if ([string]::IsNullOrWhiteSpace($Root)) {
        throw 'SandboxRoot cannot be empty or whitespace.'
    }

    $raw = $Root.Replace('/', '\').TrimEnd('\')
    if ($raw -cnotmatch '^[A-Za-z]:\\' -or
        $raw.Substring(2).Contains(':') -or
        $raw -match '(^|\\)\.\.[. ]*(\\|\z)') {
        throw 'SandboxRoot must be an absolute local path without parent traversal.'
    }

    $leaf = [System.IO.Path]::GetFileName($raw)
    if ($leaf -cnotmatch '^pw11-test-[A-Za-z0-9_-]+\z') {
        throw 'Invalid sandbox directory name.'
    }

    $full = [System.IO.Path]::GetFullPath($raw)
    $temp = [System.IO.Path]::GetFullPath([System.IO.Path]::GetTempPath())
    $expected = [System.IO.Path]::Combine($temp, $leaf)
    if (-not [string]::Equals($full, $expected, [System.StringComparison]::OrdinalIgnoreCase)) {
        throw 'SandboxRoot must be a direct child of the temporary directory.'
    }

    $drive = [System.IO.DriveInfo]::new([System.IO.Path]::GetPathRoot($full))
    if ($drive.DriveType -eq [System.IO.DriveType]::Network -or
        $drive.DriveType -eq [System.IO.DriveType]::Unknown -or
        $drive.DriveType -eq [System.IO.DriveType]::NoRootDirectory) {
        throw 'SandboxRoot must be on a local drive.'
    }

    Assert-SafeItem -Path $full -Directory $true -Required $true
    return $full
}

function Assert-InstallPaths {
    if ($isSandbox) {
        Assert-SafeItem -Path $sandboxPath -Directory $true -Required $true
        Assert-SafeItem -Path $localAppData -Directory $true
        Assert-SafeItem -Path $localPrograms -Directory $true
        Assert-SafeItem -Path $desktopDir -Directory $true
        Assert-SafeItem -Path $startMenuDir -Directory $true
        Assert-SafeItem -Path $programsDir -Directory $true
    }

    Assert-SafeItem -Path $installDir -Directory $true
    Assert-SafeItem -Path $installedExe -Directory $false
    Assert-SafeItem -Path $installedIco -Directory $false
}

function Initialize-ShortcutPath {
    param([string]$LinkPath)

    Assert-InstallPaths
    $attributes = Get-PathAttributes -Path $LinkPath
    if ($null -eq $attributes) { return }

    if (($attributes -band [System.IO.FileAttributes]::Directory) -ne 0) {
        throw "Unexpected directory at shortcut path: $LinkPath"
    }

    # Delete the reparse point itself before WScript opens the shortcut.
    if (($attributes -band [System.IO.FileAttributes]::ReparsePoint) -ne 0) {
        [System.IO.File]::Delete($LinkPath)
        if ($null -ne (Get-PathAttributes -Path $LinkPath)) {
            throw "Cannot clear shortcut path: $LinkPath"
        }
    }
}

function Assert-ShortcutFile {
    param([string]$LinkPath)

    $attributes = Get-PathAttributes -Path $LinkPath
    if ($null -eq $attributes) {
        throw "Required shortcut does not exist: $LinkPath"
    }
    if (($attributes -band [System.IO.FileAttributes]::Directory) -ne 0) {
        throw "Unexpected directory at shortcut path: $LinkPath"
    }
    # OneDrive may mark a newly saved shortcut as a reparse point.
}

function Test-RunValue {
    $registryPath = $runKey.Substring('HKCU:\'.Length)
    $key = [Microsoft.Win32.Registry]::CurrentUser.OpenSubKey($registryPath, $false)
    if ($null -eq $key) { return $false }

    try {
        return ($key.GetValueNames() -contains 'PulseWin11_Autopilot')
    } finally {
        $key.Dispose()
    }
}

function Test-PulseProcessPath {
    param([System.Diagnostics.Process]$Process)

    $processPath = $null
    try { $processPath = $Process.Path } catch { $processPath = $null }

    if ([string]::IsNullOrWhiteSpace($processPath)) {
        try {
            $info = Get-CimInstance -ClassName Win32_Process -Filter "ProcessId = $($Process.Id)" -ErrorAction Stop
            if ($null -ne $info) { $processPath = $info.ExecutablePath }
        } catch {
            $processPath = $null
        }
    }

    if ([string]::IsNullOrWhiteSpace($processPath)) {
        Write-Warning "Cannot read executable path for PID $($Process.Id). Process left untouched."
        return $false
    }

    try {
        $fullPath = [System.IO.Path]::GetFullPath($processPath)
    } catch {
        Write-Warning "Invalid executable path for PID $($Process.Id). Process left untouched."
        return $false
    }

    return [string]::Equals($fullPath, $installedExe, [System.StringComparison]::OrdinalIgnoreCase)
}

function Get-PulseTargets {
    try {
        $processes = @(Get-Process -Name 'PulseWin11' -ErrorAction Stop)
    } catch {
        if ($_.FullyQualifiedErrorId.Split(',')[0] -eq 'NoProcessFoundForGivenName') {
            return
        }
        throw
    }

    foreach ($p in $processes) {
        if (Test-PulseProcessPath -Process $p) {
            $p
        } else {
            $p.Dispose()
        }
    }
}

function Test-PulseIdentity {
    param(
        [System.Diagnostics.Process]$Process,
        [int]$ProcessId,
        $Started
    )

    if ($Process.HasExited -or $Process.Id -ne $ProcessId) { return $false }

    try {
        $current = [System.Diagnostics.Process]::GetProcessById($ProcessId)
    } catch [System.ArgumentException] {
        return $false
    }

    try {
        if ($current.Id -ne $ProcessId -or $current.HasExited) { return $false }
        if ($null -ne $Started) {
            $currentStart = $null
            try { $currentStart = $current.StartTime } catch { $currentStart = $null }
            if ($null -eq $currentStart) {
                Write-Warning "Cannot verify start time for PID $ProcessId. Process left untouched."
                return $false
            }
            if ($currentStart -ne $Started) { return $false }
        }
        return (Test-PulseProcessPath -Process $current)
    } finally {
        $current.Dispose()
    }
}

function Stop-PulseTargets {
    $failures = New-Object 'System.Collections.Generic.List[string]'
    $closed = $false

    foreach ($p in @(Get-PulseTargets)) {
        $processId = $p.Id
        try {
            $started = $null
            try { $started = $p.StartTime } catch { $started = $null }
            if ($p.HasExited) { continue }
            if ($null -eq $started) {
                Write-Warning "Cannot verify start time for PID $processId. Process left untouched."
                continue
            }
            if (-not (Test-PulseIdentity -Process $p -ProcessId $processId -Started $started)) { continue }

            $p.Refresh()
            if ($p.HasExited) { continue }
            if ($p.MainWindowHandle -ne [System.IntPtr]::Zero) {
                $null = $p.CloseMainWindow()
                if ($p.WaitForExit(2000)) {
                    $closed = $true
                    continue
                }
            }

            if ($p.HasExited) {
                $closed = $true
                continue
            }
            if (-not (Test-PulseIdentity -Process $p -ProcessId $processId -Started $started)) { continue }

            Stop-Process -InputObject $p -Force -ErrorAction Stop
            if (-not $p.WaitForExit(5000)) {
                throw "Timeout waiting for PID $processId to exit."
            }
            $closed = $true
        } catch {
            $failure = $_.Exception.Message
            $exited = $false
            try { $exited = $p.HasExited } catch { $exited = $false }
            if ($exited) {
                $closed = $true
            } else {
                $failures.Add("PID $processId - $failure")
            }
        } finally {
            $p.Dispose()
        }
    }

    if ($closed) {
        Write-Host 'PulseWin11 was closed. Open it again after installation.'
    }
    if ($failures.Count -gt 0) { throw ($failures -join ' | ') }
}

function Copy-InstallFile {
    param([string]$Source, [string]$Destination)

    $lastFailure = $null
    for ($attempt = 1; $attempt -le 5; $attempt++) {
        try {
            Assert-InstallPaths
            Copy-Item -LiteralPath $Source -Destination $Destination -Force -ErrorAction Stop
            return
        } catch {
            $lastFailure = $_
            if ($attempt -lt 5) { Start-Sleep -Milliseconds 300 }
        }
    }
    throw $lastFailure
}

try {
    if ($isSandbox) {
        $sandboxPath = Get-ValidatedSandboxRoot -Root $SandboxRoot
        $leaf = [System.IO.Path]::GetFileName($sandboxPath)
        $localAppData = [System.IO.Path]::Combine($sandboxPath, 'LocalAppData')
        $desktopDir = [System.IO.Path]::Combine($sandboxPath, 'Desktop')
        $startMenuDir = [System.IO.Path]::Combine($sandboxPath, 'StartMenu')
        $runKey = "HKCU:\Software\PulseWin11_SandboxTest\$leaf\Run"
    } else {
        $localAppData = $env:LOCALAPPDATA
        $desktopDir = [Environment]::GetFolderPath('Desktop')
        $startMenuDir = [Environment]::GetFolderPath('StartMenu')
        $runKey = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run'
    }

    if ([string]::IsNullOrWhiteSpace($localAppData) -or
        [string]::IsNullOrWhiteSpace($desktopDir) -or
        [string]::IsNullOrWhiteSpace($startMenuDir)) {
        throw 'Cannot resolve the current user installation directories.'
    }

    $localPrograms = [System.IO.Path]::Combine($localAppData, 'Programs')
    $installDir = [System.IO.Path]::GetFullPath([System.IO.Path]::Combine($localPrograms, 'PulseWin11'))
    $installedExe = [System.IO.Path]::GetFullPath([System.IO.Path]::Combine($installDir, 'PulseWin11.exe'))
    $installedIco = [System.IO.Path]::Combine($installDir, 'pulse.ico')
    $programsDir = [System.IO.Path]::Combine($startMenuDir, 'Programs')
    $desktopLink = [System.IO.Path]::Combine($desktopDir, 'PulseWin11.lnk')
    $startLink = [System.IO.Path]::Combine($programsDir, 'PulseWin11.lnk')

    Assert-InstallPaths
    if ($isSandbox) { Write-Host "SANDBOX -> $sandboxPath" }

    $srcDir = $PSScriptRoot
    $exeSrc = [System.IO.Path]::Combine($srcDir, 'PulseWin11.exe')
    $icoSrc = [System.IO.Path]::Combine($srcDir, 'pulse.ico')
    $buildScript = [System.IO.Path]::Combine($srcDir, 'build.ps1')

    $exeAttributes = Get-PathAttributes -Path $exeSrc
    if ($null -eq $exeAttributes) {
        $buildAttributes = Get-PathAttributes -Path $buildScript
        if ($null -eq $buildAttributes -or
            ($buildAttributes -band [System.IO.FileAttributes]::Directory) -ne 0) {
            throw "PulseWin11.exe is missing and build.ps1 was not found: $buildScript"
        }

        try {
            $global:LASTEXITCODE = 0
            & $buildScript
            $buildExitCode = $LASTEXITCODE
            $exeCreated = Test-Path -LiteralPath $exeSrc -PathType Leaf -ErrorAction Stop
            if ($buildExitCode -ne 0 -or -not $exeCreated) {
                throw "Build failed or PulseWin11.exe was not created. Exit code: $buildExitCode"
            }
        } catch {
            throw "Cannot build PulseWin11.exe: $($_.Exception.Message)"
        }
    } elseif (($exeAttributes -band [System.IO.FileAttributes]::Directory) -ne 0) {
        throw "Expected an executable file: $exeSrc"
    }

    $icoAttributes = Get-PathAttributes -Path $icoSrc
    if ($null -ne $icoAttributes -and
        ($icoAttributes -band [System.IO.FileAttributes]::Directory) -ne 0) {
        throw "Expected an icon file: $icoSrc"
    }

    Assert-InstallPaths
    Stop-PulseTargets
    Assert-InstallPaths

    $null = [System.IO.Directory]::CreateDirectory($installDir)
    if ($isSandbox) {
        $null = [System.IO.Directory]::CreateDirectory($desktopDir)
    }
    $null = [System.IO.Directory]::CreateDirectory($programsDir)
    Assert-InstallPaths

    Copy-InstallFile -Source $exeSrc -Destination $installedExe
    if ($null -ne $icoAttributes) {
        Copy-InstallFile -Source $icoSrc -Destination $installedIco
    }

    Assert-InstallPaths
    $hasIcon = Test-Path -LiteralPath $installedIco -PathType Leaf -ErrorAction Stop
    # Preserve Unicode text in Windows PowerShell 5.1 without a BOM.
    $description = 'PulseWin11 {0} Otonom Sistem Denetim, Termal G{1}{2} & H{3}zland{3}rma Merkezi' -f [char]0x2014, [char]0x00FC, [char]0x00E7, [char]0x0131
    $wsh = $null
    $startShortcut = $null
    $deskShortcut = $null
    $shortcutErrors = New-Object 'System.Collections.Generic.List[string]'

    try {
        $wsh = New-Object -ComObject WScript.Shell

        Initialize-ShortcutPath -LinkPath $startLink
        $startShortcut = $wsh.CreateShortcut($startLink)
        $startShortcut.TargetPath = $installedExe
        $startShortcut.WorkingDirectory = $installDir
        $startShortcut.Description = $description
        if ($hasIcon) { $startShortcut.IconLocation = $installedIco }
        $startShortcut.Save()
        Assert-ShortcutFile -LinkPath $startLink

        Initialize-ShortcutPath -LinkPath $desktopLink
        $deskShortcut = $wsh.CreateShortcut($desktopLink)
        $deskShortcut.TargetPath = $installedExe
        $deskShortcut.WorkingDirectory = $installDir
        $deskShortcut.Description = $description
        if ($hasIcon) { $deskShortcut.IconLocation = $installedIco }
        $deskShortcut.Save()
        Assert-ShortcutFile -LinkPath $desktopLink
    } catch {
        $shortcutErrors.Add($_.Exception.Message)
    } finally {
        foreach ($comObject in @($startShortcut, $deskShortcut, $wsh)) {
            if ($null -ne $comObject) {
                try {
                    if ([System.Runtime.InteropServices.Marshal]::IsComObject($comObject)) {
                        $null = [System.Runtime.InteropServices.Marshal]::FinalReleaseComObject($comObject)
                    }
                } catch {
                    $shortcutErrors.Add("COM release failed: $($_.Exception.Message)")
                }
            }
        }
        $startShortcut = $null
        $deskShortcut = $null
        $wsh = $null
    }

    if ($shortcutErrors.Count -gt 0) { throw ($shortcutErrors -join ' | ') }

    Assert-InstallPaths
    Assert-SafeItem -Path $installedExe -Directory $false -Required $true
    Assert-ShortcutFile -LinkPath $desktopLink
    Assert-ShortcutFile -LinkPath $startLink

    $existingAutostart = $false
    if ($EnableAutostart) {
        if (-not (Test-Path -LiteralPath $runKey -ErrorAction Stop)) {
            $registryPath = $runKey.Substring('HKCU:\'.Length)
            $createdKey = [Microsoft.Win32.Registry]::CurrentUser.CreateSubKey($registryPath)
            if ($null -eq $createdKey) { throw "Cannot create registry key: $runKey" }
            $createdKey.Dispose()
        }

        $runValue = '"{0}" --tray' -f $installedExe
        Set-ItemProperty -LiteralPath $runKey -Name 'PulseWin11_Autopilot' -Value $runValue -Type String -ErrorAction Stop
    } else {
        $existingAutostart = Test-RunValue
    }

    Write-Host "INSTALLED OK -> $installedExe"
    if ($EnableAutostart) {
        Write-Host 'Shortcuts created on Desktop & Start Menu; start at login enabled.'
    } elseif ($existingAutostart) {
        Write-Host 'Shortcuts created on Desktop & Start Menu; existing start-at-login setting preserved.'
    } else {
        Write-Host 'Shortcuts created on Desktop & Start Menu. Start at login was not enabled (use -EnableAutostart).'
    }
    exit 0
} catch {
    Write-Host "Installation failed: $($_.Exception.Message)" -ForegroundColor Red
    exit 1
}
