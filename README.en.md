# PulseWin11

An open-source maintenance tool for Windows 10 and 11: system health report, power profiles, privacy tweaks, disk cleanup and optional automation rules. It is a single `.exe`, needs no installer or account, and collects no data.

**Download:** [PulseWin11.exe (latest stable)](https://github.com/huseyinyalciinn/pulsewin11/releases/latest/download/PulseWin11.exe) · [All releases](https://github.com/huseyinyalciinn/pulsewin11/releases) · [Türkçe](README.md)

![PulseWin11 main window](screenshots/01_self_audit_dashboard.png)

> This page describes the `main` branch. See [CHANGELOG.md](CHANGELOG.md) for what differs from the latest stable release.

## What it does

- **Health report:** scans memory, power, disk, security and settings; gives a 0–100 score with findings. Exports to HTML.
- **Power profiles:** four presets for the processor limits and energy preference of the Windows power plan.
- **Memory:** trims the working set of background apps; skips the foreground window and system processes.
- **Privacy and UI tweaks:** registry settings for telemetry, ads, Copilot, Bing search and similar. The original value is backed up first.
- **App removal:** removes some preinstalled apps for the current user.
- **Disk cleanup:** temporary files, crash dumps, update leftovers and browser caches. Cookies, passwords and history are not touched.
- **Startup, services, processes, network:** lists them with their digital signatures and lets you disable what you pick.
- **Risk scan:** unsigned running processes, IFEO entries and the hosts file; files can be quarantined.
- **DNS:** measures latency to preset resolvers and applies the one you choose.
- **Autopilot:** "if → then" rules that automate the above. **Off by default.**

## What it does not do

- It does not overclock the CPU; it only changes Windows power settings.
- It does not fix hardware problems (overheating, a dead battery, a slow disk).
- Trimming memory is not a lasting speed-up; Windows already uses free memory as cache.
- The "Silent & Cool" profile lowers fan noise and peak performance together.
- On a healthy, up-to-date system the difference may be small.

## Safety model

- **No telemetry.** The only network request is the GitHub version check you trigger with the Update button.
- **Windows security is left alone.** No code changes Defender, Firewall, UAC or Windows Update settings.
- **It asks first.** Removing apps, stopping services, disk cleanup, quarantine, profile import and one-click self-heal start with a confirmation that lists what will happen. Nothing is pre-selected.
- **It backs up first.** Registry and service changes are not applied unless the original value was saved under `%LOCALAPPDATA%\PulseWin11\Snapshots`.
- **It reports what happened.** Results are read back and verified.
- **No dependencies.** Only the .NET Framework and Win32 APIs that ship with Windows.

Registry tweaks, service start modes, startup items and the last quarantined file can be undone from inside the program. Power plan changes, DNS servers, removed apps and deleted files cannot; create a restore point before large changes.

Releases are built from source on GitHub Actions. They are **not code-signed yet**, so Windows SmartScreen shows a warning on first run. Verify a download with:

```powershell
Get-FileHash .\PulseWin11.exe -Algorithm SHA256        # compare with SHA256SUMS.txt on the release page
gh attestation verify .\PulseWin11.exe --owner huseyinyalciinn
```

## Command line

```
PulseWin11.exe                Open the main window
PulseWin11.exe --tray         Start in the system tray
PulseWin11.exe --self-audit   Print the health score and findings (changes nothing)
PulseWin11.exe --clean-ram    Trim background memory
PulseWin11.exe --clean-disk   Permanently delete temporary files and caches
PulseWin11.exe --auto-heal    Memory + disk cleanup + recommended tweaks (does not ask)
PulseWin11.exe --version      Print the version
PulseWin11.exe --help         List the options
```

## Languages

The interface is complete in Turkish and English. Arabic, German, Spanish, French, Russian and Chinese currently cover the main menu and headings; other text falls back to English.

## Build from source

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
```

No extra tools are needed; the script uses the C# compiler that ships with Windows. See [CONTRIBUTING.md](CONTRIBUTING.md).

Developer: Hüseyin Yalçın ([@Huseyinyallcin](https://x.com/Huseyinyallcin)) · License: [MIT](LICENSE)
