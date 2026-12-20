# PulseWin11 — Microsoft Partner Center & Store Playbook (`Store ID: 9MVJS0HL1HQ6`)

> **Official Microsoft Store Identity (Provisioned 2026-12-19 — `$0` Individual Account):**
> - **Store ID:** `9MVJS0HL1HQ6` · **URL:** `https://apps.microsoft.com/detail/9MVJS0HL1HQ6`
> - **Store Protocol:** `ms-windows-store://pdp/?productid=9MVJS0HL1HQ6`
> - **WinGet Store Install (LIVE ✅):** `winget install 9MVJS0HL1HQ6 --source msstore`
> - **`Package/Identity/Name`:** `HuseyinDev.PulseWin11`
> - **`Package/Identity/Publisher`:** `CN=8BBAD36F-67B2-4421-AC39-94E1AFC017D7`
> - **`Package/Properties/PublisherDisplayName`:** `HuseyinDev`
> - **Package Family Name (PFN):** `HuseyinDev.PulseWin11_3kb6kfx6cbxjr`

---

## 1. Key Engineering Lessons Learned (MSIX vs EXE/MSI & Wintoys Standard)
1. **Why `MSIX` (`$0` Free Microsoft Signing) beats `EXE/MSI` (`$300–$500/yr` Paid CA Cert):**
   - Submitting `EXE or MSI app` requires purchasing a commercial Authenticode HSM certificate from a Microsoft Trusted Root CA (self-signed is rejected).
   - Submitting `MSIX or PWA app` lets Microsoft host the binary on its global CDN **and sign it with Microsoft's trusted Store certificate for `$0`**, completely eliminating Windows SmartScreen warnings and auto-syncing into `winget --source msstore`.
2. **Solving the MSIX `HKCU` Registry Virtualization Trap (Wintoys Benchmark):**
   - Standard `runFullTrust` MSIX packages trap `HKCU` registry writes in an isolated container `user.dat` (invisible to Windows Explorer / Copilot / Edge) and block `Verb = "runas"` elevation.
   - `packaging/msix/AppxManifest.xml` uses the Wintoys Microsoft Store standard: `runFullTrust` + `allowElevation` + `unvirtualizedResources` with `<desktop6:RegistryWriteVirtualization>disabled</desktop6:RegistryWriteVirtualization>` and `<desktop6:FileSystemWriteVirtualization>disabled</desktop6:FileSystemWriteVirtualization>`.
   - `build-msix.ps1` also supports `-CapabilityMode Standard` (`runFullTrust` only) as a fallback build, and `.github/workflows/msix-store.yml` compiles both `.msix` packages automatically on `windows-latest` (`makeappx.exe`).

---

## 2. Store Listing Copy (EN / TR) & Notes for Certification
- **EN Title:** `PulseWin11`
- **EN Short Description:** `Lightweight, open-source Windows 11 health audit, privacy, thermal monitor & safe cleanup. Never touches Defender, Firewall, UAC or Windows Update.`
- **TR Başlık:** `PulseWin11`
- **TR Kısa Açıklama:** `Açık kaynaklı, hafif Windows 11 sağlık denetimi, gizlilik, termal izleme ve güvenli temizlik aracı. Defender, Firewall, UAC ve Windows Update'e asla dokunmaz.`
- **Privacy Policy URL:** `https://github.com/huseyinyalciinn/pulsewin11/blob/main/SECURITY.md`
- **Category:** `Utilities & tools` (`System & utilities`) · **Pricing:** `Free` (`$0`) · **Age Rating:** `IARC 3+ / Everyone`
- **Notes for Certification (copy-paste into Partner Center):**
  > PulseWin11 is a 100% open-source, MIT-licensed Windows 11 health audit, thermal telemetry, safe temp cleanup, and reversible privacy configuration utility (source: https://github.com/huseyinyalciinn/pulsewin11). It collects zero telemetry and never modifies Windows Defender, Firewall, UAC, or Windows Update. It declares `unvirtualizedResources` (disabling HKCU registry/filesystem write virtualization) so user-selected Explorer/Copilot privacy settings apply to the real host user profile and atomic JSON undo snapshots persist in `%LOCALAPPDATA%\PulseWin11\Snapshots`, and `allowElevation` only when the user explicitly clicks Administrator elevation for HKLM policy or service actions.

---

## 3. Full Partner Center Feature Roadmap
- **Package Flights & Customer Groups:** Canary ring testing before 100% staged rollout.
- **Analytics & Health:** Zero-telemetry acquisition funnels, install success rates, and OS-level crash/hang stack traces without adding telemetry code to `PulseWin11.exe`.
- **Store Badges & `winget --source msstore`:** Official Microsoft Store badge (`9MVJS0HL1HQ6`) and `winget install 9MVJS0HL1HQ6 --source msstore` published across `README.md`, 8 localized READMEs, and `docs/index.html`.
- **100% Free & MIT Open Source Policy (SignPath Compatible):** PulseWin11 remains 100% free and MIT open source forever with zero paywalls, paid add-ons, or locked features. Project sustainability is supported exclusively through voluntary community sponsorship (GitHub Sponsors).
