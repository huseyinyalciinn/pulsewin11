# Uninstalls PulseWin11 for the current user.
param(
    [Parameter(DontShow)][string]$SandboxRoot
)

$ErrorActionPreference = 'Stop'
$isSandbox = $PSBoundParameters.ContainsKey('SandboxRoot')
$errors = New-Object 'System.Collections.Generic.List[string]'

function Get-PathAttributes {
    param([string]$Path)

    try {
        return [System.IO.File]::GetAttributes($Path)
    } catch [System.IO.FileNotFoundException], [System.IO.DirectoryNotFoundException] {
        return $null
    }
}

function Assert-SafeDirectory {
    param([string]$Path, [bool]$Required = $false)

    $attributes = Get-PathAttributes -Path $Path
    if ($null -eq $attributes) {
        if ($Required) { throw "Required directory does not exist: $Path" }
        return
    }

    if (($attributes -band [System.IO.FileAttributes]::ReparsePoint) -ne 0) {
        throw "Reparse point rejected: $Path"
    }
    if (($attributes -band [System.IO.FileAttributes]::Directory) -eq 0) {
        throw "Expected a directory: $Path"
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

    Assert-SafeDirectory -Path $full -Required $true
    return $full
}

function Assert-SandboxParents {
    if (-not $isSandbox) { return }

    Assert-SafeDirectory -Path $sandboxPath -Required $true
    Assert-SafeDirectory -Path $localAppData
    Assert-SafeDirectory -Path $localPrograms
    Assert-SafeDirectory -Path $desktopDir
    Assert-SafeDirectory -Path $startMenuDir
    Assert-SafeDirectory -Path $programsDir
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
                if ($p.WaitForExit(2000)) { continue }
            }

            if ($p.HasExited) { continue }
            if (-not (Test-PulseIdentity -Process $p -ProcessId $processId -Started $started)) { continue }

            Stop-Process -InputObject $p -Force -ErrorAction Stop
            if (-not $p.WaitForExit(5000)) {
                throw "Timeout waiting for PID $processId to exit."
            }
        } catch {
            $failure = $_.Exception.Message
            $exited = $false
            try { $exited = $p.HasExited } catch { $exited = $false }
            if (-not $exited) { $failures.Add("PID $processId - $failure") }
        } finally {
            $p.Dispose()
        }
    }

    if ($failures.Count -gt 0) { throw ($failures -join ' | ') }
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

function Remove-PulseShortcut {
    param([string]$Path)

    Assert-SandboxParents
    $attributes = Get-PathAttributes -Path $Path
    if ($null -eq $attributes) { return }

    if (($attributes -band [System.IO.FileAttributes]::Directory) -ne 0) {
        throw "Unexpected directory at shortcut path: $Path"
    }

    if (($attributes -band [System.IO.FileAttributes]::ReparsePoint) -ne 0) {
        [System.IO.File]::Delete($Path)
        return
    }

    try {
        Remove-Item -LiteralPath $Path -Force -ErrorAction Stop
    } catch [System.Management.Automation.ItemNotFoundException] {
        if ($null -ne (Get-PathAttributes -Path $Path)) { throw }
    }
}

function Remove-SafeTreeItem {
    param([string]$Path)

    $p = $Path
    $attributes = Get-PathAttributes -Path $p
    if ($null -eq $attributes) { return }

    $isDirectory = (($attributes -band [System.IO.FileAttributes]::Directory) -ne 0)
    $isReparse = (($attributes -band [System.IO.FileAttributes]::ReparsePoint) -ne 0)

    # Never enumerate or change attributes through a junction or symbolic link.
    if ($isReparse) {
        if ($isDirectory) {
            [System.IO.Directory]::Delete($p, $false)
        } else {
            [System.IO.File]::Delete($p)
        }
        return
    }

    if ($isDirectory) {
        foreach ($child in [System.IO.Directory]::GetFileSystemEntries($p)) {
            Remove-SafeTreeItem -Path $child
        }

        $attributes = Get-PathAttributes -Path $p
        if ($null -eq $attributes) { return }
        if (($attributes -band [System.IO.FileAttributes]::ReparsePoint) -ne 0) {
            [System.IO.Directory]::Delete($p, $false)
            return
        }
        if (($attributes -band [System.IO.FileAttributes]::ReadOnly) -ne 0) {
            $newAttributes = $attributes -band (-bnot [System.IO.FileAttributes]::ReadOnly)
            [System.IO.File]::SetAttributes($p, $newAttributes)
        }
        [System.IO.Directory]::Delete($p, $false)
    } else {
        if (($attributes -band [System.IO.FileAttributes]::ReadOnly) -ne 0) {
            $newAttributes = $attributes -band (-bnot [System.IO.FileAttributes]::ReadOnly)
            [System.IO.File]::SetAttributes($p, $newAttributes)
        }
        [System.IO.File]::Delete($p)
    }
}

function Remove-InstallDirectory {
    $lastFailure = $null
    for ($attempt = 1; $attempt -le 5; $attempt++) {
        try {
            Assert-SandboxParents
            $attributes = Get-PathAttributes -Path $installDir
            if ($null -eq $attributes) { return }

            if (($attributes -band [System.IO.FileAttributes]::Directory) -eq 0 -and
                ($attributes -band [System.IO.FileAttributes]::ReparsePoint) -eq 0) {
                throw "Unexpected regular file at installation directory: $installDir"
            }

            Remove-SafeTreeItem -Path $installDir
            if ($null -ne (Get-PathAttributes -Path $installDir)) {
                throw "Installation directory still exists: $installDir"
            }
            return
        } catch {
            $lastFailure = $_
            if ($attempt -lt 5) { Start-Sleep -Milliseconds 300 }
        }
    }
    throw $lastFailure
}

# Complete all sandbox validation before any process or filesystem changes.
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
        $desktopDir = [Environment]::GetFolderPath('Desktop', [Environment+SpecialFolderOption]::DoNotVerify)
        $startMenuDir = [Environment]::GetFolderPath('StartMenu', [Environment+SpecialFolderOption]::DoNotVerify)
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
    $programsDir = [System.IO.Path]::Combine($startMenuDir, 'Programs')
    $desktopLink = [System.IO.Path]::Combine($desktopDir, 'PulseWin11.lnk')
    $startLink = [System.IO.Path]::Combine($programsDir, 'PulseWin11.lnk')

    Assert-SandboxParents
    if ($isSandbox) { Write-Host "SANDBOX -> $sandboxPath" }
} catch {
    Write-Host "Uninstall validation failed: $($_.Exception.Message)" -ForegroundColor Red
    exit 1
}

# 1. Stop only matching installed processes.
try {
    Stop-PulseTargets
} catch {
    $errors.Add("Process removal failed: $($_.Exception.Message)")
}

# 2. Remove only the application startup value.
try {
    if (Test-RunValue) {
        Remove-ItemProperty -LiteralPath $runKey -Name 'PulseWin11_Autopilot' -ErrorAction Stop
    }
} catch {
    $errors.Add("Startup value removal failed: $($_.Exception.Message)")
}

# 3. Remove the Desktop shortcut.
try {
    Remove-PulseShortcut -Path $desktopLink
} catch {
    $errors.Add("Desktop shortcut removal failed: $($_.Exception.Message)")
}

# 4. Remove the Start Menu shortcut.
try {
    Remove-PulseShortcut -Path $startLink
} catch {
    $errors.Add("Start Menu shortcut removal failed: $($_.Exception.Message)")
}

# 5. Remove the installation directory without following reparse points.
try {
    Remove-InstallDirectory
} catch {
    $errors.Add("Installation directory removal failed: $($_.Exception.Message)")
}

# Verify all five postconditions independently.
try {
    foreach ($remaining in @(Get-PulseTargets)) {
        try {
            if (-not $remaining.HasExited) {
                $errors.Add("Installed process remains: PID $($remaining.Id)")
            }
        } finally {
            $remaining.Dispose()
        }
    }
} catch {
    $errors.Add("Process verification failed: $($_.Exception.Message)")
}

try {
    if (Test-RunValue) {
        $errors.Add("Startup value remains: $runKey\PulseWin11_Autopilot")
    }
} catch {
    $errors.Add("Startup value verification failed: $($_.Exception.Message)")
}

try {
    Assert-SandboxParents
    if ($null -ne (Get-PathAttributes -Path $desktopLink)) {
        $errors.Add("Desktop shortcut remains: $desktopLink")
    }
} catch {
    $errors.Add("Desktop shortcut verification failed: $($_.Exception.Message)")
}

try {
    Assert-SandboxParents
    if ($null -ne (Get-PathAttributes -Path $startLink)) {
        $errors.Add("Start Menu shortcut remains: $startLink")
    }
} catch {
    $errors.Add("Start Menu shortcut verification failed: $($_.Exception.Message)")
}

try {
    Assert-SandboxParents
    if ($null -ne (Get-PathAttributes -Path $installDir)) {
        $errors.Add("Installation directory remains: $installDir")
    }
} catch {
    $errors.Add("Installation directory verification failed: $($_.Exception.Message)")
}

if ($errors.Count -eq 0) {
    Write-Host 'PulseWin11 uninstalled cleanly.'
    exit 0
}

Write-Host 'PulseWin11 uninstall failed.' -ForegroundColor Red
foreach ($message in $errors) {
    Write-Host "- $message" -ForegroundColor Red
}
exit 1
