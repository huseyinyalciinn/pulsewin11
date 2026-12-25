<div align="center">

🌐 **Language / Dil:** [🇹🇷 Türkçe](docs/README.tr.md) | [🇬🇧 English](README.md) | [🇩🇪 Deutsch](docs/README.de.md) | [🇪🇸 Español](docs/README.es.md) | [🇫🇷 Français](docs/README.fr.md) | [🇸🇦 العربية](docs/README.ar.md) | [🇷🇺 Русский](docs/README.ru.md) | [🇨🇳 中文](docs/README.zh.md) | [🇯🇵 日本語](docs/README.ja.md)

# ⚡ PulseWin11

**Make Windows 10 & 11 faster, quieter, and cleaner in one click — a single ~325 KB open-source `.exe` (or Microsoft-signed Store MSIX) with zero telemetry and full undo snapshots.**

[![Microsoft Store](https://img.shields.io/badge/Microsoft%20Store-9MVJS0HL1HQ6-0078D4?logo=microsoft&logoColor=white)](https://apps.microsoft.com/detail/9MVJS0HL1HQ6)
[![Build](https://github.com/huseyinyalciinn/pulsewin11/actions/workflows/build.yml/badge.svg)](https://github.com/huseyinyalciinn/pulsewin11/actions/workflows/build.yml)
[![Release](https://img.shields.io/github/v/release/huseyinyalciinn/pulsewin11)](https://github.com/huseyinyalciinn/pulsewin11/releases/latest)
[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](LICENSE)

[**🪟 Get from Microsoft Store (Signed, SmartScreen-free)**](https://apps.microsoft.com/detail/9MVJS0HL1HQ6) · [**⬇️ Download Portable `.exe`**](https://github.com/huseyinyalciinn/pulsewin11/releases/latest/download/PulseWin11.exe) · [**🎬 60s YouTube Demo**](https://youtu.be/2fhcsi9lLJ8) · [**🌐 Official Website**](https://huseyinyalciinn.github.io/pulsewin11/) · [**📦 All Releases**](https://github.com/huseyinyalciinn/pulsewin11/releases) · [**📋 Changelog**](CHANGELOG.md)

</div>

![PulseWin11 main window](screenshots/01_self_audit_dashboard.png)

> This page describes the `main` branch. See [CHANGELOG.md](CHANGELOG.md) for what differs from the latest stable release.

## What it does

| Area | Capabilities |
| --- | --- |
| **Health report** | Scans memory, power, disk, security, and Windows settings; produces a 0–100 score with findings and exports to HTML. |
| **Power profiles** | Four ready-made presets for processor min/max limits and energy preference in the active Windows power plan. |
| **Memory** | Trims the working set of background apps while skipping the foreground window and critical system processes. |
| **Privacy & UI tweaks** | Registry settings for telemetry, ads, Copilot, Bing search, and more — original values are backed up first. |
| **App removal** | Removes selected preinstalled apps (Clipchamp, News, Solitaire, etc.) for the current user. |
| **Disk cleanup** | Clears temporary files, crash dumps, update leftovers, and browser caches without touching cookies, passwords, or history. |
| **Startup & services** | Lists startup entries and background services with their digital signatures so you can disable only what you choose. |
| **Process & network view** | Displays running processes, resource usage, and active network connections. |
| **Risk scan** | Checks unsigned running processes, IFEO entries, and the `hosts` file; lets you quarantine suspicious files. |
| **DNS** | Benchmarks latency across preset DNS resolvers and applies your chosen one. |
| **Autopilot** | "If → Then" automation rules for the actions above. **Off by default.** |

## What it does not do

- Does not overclock the CPU; it only adjusts standard Windows power plan settings.
- Does not replace `explorer.exe`, the taskbar, or core Windows shell components.
- Does not fix hardware issues (overheating paste, worn battery, failing disk).
- Trimming memory is not a permanent speed-up; Windows already uses free memory as cache.
- The "Silent & Cool" profile lowers fan noise and peak performance together.
- On an already healthy, up-to-date system, the difference may be small.

## Safety model

- **No telemetry.** Zero data collection. The only network request is the GitHub version check triggered when you click Update.
- **Windows security stays untouched.** No code alters Defender, Firewall, UAC, or Windows Update.
- **Asks before acting.** App removal, service stops, disk cleanup, quarantine, profile import, and one-click self-heal all open a confirmation dialog listing exact changes. Nothing is pre-selected.
- **Backs up before changing.** Registry and service changes are not applied unless the original value is saved under `%LOCALAPPDATA%\PulseWin11\Snapshots`.
- **Verifies real results.** Operations are read back and verified (e.g., "3/5 services stopped").
- **Zero external dependencies.** Built purely with the .NET Framework and Win32 APIs that ship with Windows.

### Reversible vs. non-reversible changes

| Change | Reversible inside PulseWin11? |
| --- | --- |
| Registry tweaks | Yes |
| Service startup type | Yes |
| Startup items | Yes |
| Quarantined file | Yes (last file) |
| Power plan settings | No — reset from Windows Power Options |
| DNS servers | No — reset with "Automatic (DHCP)" |
| Removed apps | No — reinstall from Microsoft Store |
| Deleted files | No |

Use the built-in **Create Restore Point** button before making major changes.

### Verify your download

- **Microsoft Store (`9MVJS0HL1HQ6`) & WinGet:** Distributed as an official MSIX signed by Microsoft (zero SmartScreen warning):
  ```powershell
  winget install 9MVJS0HL1HQ6 --source msstore
  ```
- **Portable GitHub `.exe`:** Compiled transparently from source on GitHub Actions. Portable `.exe` releases are not individually code-signed yet, so Windows SmartScreen may show a warning on first run.

```powershell
# Compare SHA-256 against SHA256SUMS.txt on the release page
Get-FileHash .\PulseWin11.exe -Algorithm SHA256

# Verify GitHub build attestation (requires GitHub CLI)
gh attestation verify .\PulseWin11.exe --owner huseyinyalciinn
```

Details: [SECURITY.md](SECURITY.md) · **VirusTotal (`v2.4.2`):** [66/67 clean](https://www.virustotal.com/gui/file/6feb22fbc5ee07112ab010d3bf89e1839df98ea6cbca7e441936ca86b94fb432) · **VirusTotal (`v2.4.1`):** [66/69 clean](https://www.virustotal.com/gui/file/e24056ecb06a9f50f82fb562962366063eea0306a49fde2737c527c08c70b141) · **VirusTotal (`v2.4.0`):** [66/69 clean](https://www.virustotal.com/gui/file/da56bd406cc6179d0f7ebad68d240fe8e2d3dcca763c4bb3897a9293c234a135) *(Kaspersky, Bitdefender, ESET, Malwarebytes, and CrowdStrike all report clean; the 3 heuristic flags are common false positives on freshly compiled unsigned `.NET` binaries).*

## Quick start & CLI

Install from the **[Microsoft Store](https://apps.microsoft.com/detail/9MVJS0HL1HQ6)** (Microsoft-signed, automatic updates) via WinGet, or run the portable `PulseWin11.exe` directly. Operations that modify HKLM registry keys, services, or DNS will prompt to relaunch as administrator.

```powershell
# Official Microsoft Store install via WinGet (signed, no SmartScreen warning)
winget install 9MVJS0HL1HQ6 --source msstore
```

```text
PulseWin11.exe                Open the main window
PulseWin11.exe --tray         Start minimized in the system tray
PulseWin11.exe --self-audit   Print health score and findings (read-only)
PulseWin11.exe --clean-ram    Trim background memory
PulseWin11.exe --clean-disk   Permanently delete temporary files and caches
PulseWin11.exe --auto-heal    Memory + disk cleanup + recommended tweaks (no prompt)
PulseWin11.exe --version      Print version
PulseWin11.exe --help         List options
```

CLI modes do not show confirmation dialogs. Exit code `0` means success, `2` means an unknown option.

### Optional install / uninstall

```powershell
powershell -ExecutionPolicy Bypass -File .\install.ps1                    # create shortcuts
powershell -ExecutionPolicy Bypass -File .\install.ps1 -EnableAutostart   # start in tray at sign-in
powershell -ExecutionPolicy Bypass -File .\uninstall.ps1                  # remove PulseWin11
```

## Screenshots

| Autopilot & rules | Smart RAM Guard | Power & thermal profiles |
| --- | --- | --- |
| ![Autopilot](screenshots/02_autopilot_programmable_rules.png) | ![Memory](screenshots/03_smart_ram_guard.png) | ![Power](screenshots/04_laptop_thermal_power.png) |

## Build from source

No external SDK or NuGet packages needed — compiles with the C# compiler built into Windows:

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
```

Every pull request is compiled and tested on a Windows runner via GitHub Actions. See [CONTRIBUTING.md](CONTRIBUTING.md).

## Roadmap

- Digital code signing for releases (SignPath Foundation)
- Protected storage for snapshots read by elevated operations
- Built-in undo for power plan and DNS changes
- Complete UI translations for the remaining 6 languages (and Japanese desktop UI)
- Expanded unit test suite

## FAQ

**Does PulseWin11 work on Windows 10?**  
Yes — PulseWin11 runs on **Windows 10 (2004+ / Build 19041+)** and Windows 11, both via the Microsoft Store MSIX package (`9MVJS0HL1HQ6`) and the portable `.exe`. Health audits, RAM trimming, disk cleanup, power profiles, startup/service signature checks, and risk scanning work across both. Windows 11-only policies (Recall, Click to Do, Copilot taskbar buttons) have no effect on Windows 10 and remain safely reversible via JSON snapshots.

---

👨‍💻 **Developed by Hüseyin Yalçın** · License: [MIT](LICENSE)
🌐 [yalcinailesi.org.tr](https://yalcinailesi.org.tr) · 𝕏 [@Huseyinyallcin](https://x.com/Huseyinyallcin) · 💻 [GitHub](https://github.com/huseyinyalciinn) · ✉️ [huseyinyalciinn@gmail.com](mailto:huseyinyalciinn@gmail.com)
