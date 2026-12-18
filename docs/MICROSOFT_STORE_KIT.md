# PulseWin11 — Microsoft Store (`$0` Individual) Submission Kit

> **Why Microsoft Store?** Microsoft removed the `$19` registration fee for individual developers (`https://storedeveloper.microsoft.com/`). Store-submitted `runFullTrust` MSIX packages are **signed by Microsoft for free**, eliminating Windows SmartScreen warnings for end users.

## 1. Prerequisites (Founder Action `K-MS`)
1. Register a free individual developer account at `https://storedeveloper.microsoft.com/`.
2. Reserve the app name **PulseWin11** in Partner Center.
3. Copy your assigned `Package/Identity/Name` and `Package/Identity/Publisher` from *Product Management → Product identity*.

## 2. Build the MSIX Package
```powershell
.\packaging\msix\build-msix.ps1 -Publisher "CN=<YOUR-PARTNER-CENTER-ID>" -Version "2.4.2.0"
```
- Produces `PulseWin11-2.4.2.0.msix` (if Windows SDK `makeappx.exe` is installed) or a verified `msix-layout\` folder.
- No paid code signing certificate is required for Store submission; Microsoft signs the package during certification.

## 3. Store Listing Copy (EN / TR)
- **EN Title:** `PulseWin11 — Windows 11 Audit & Cleanup`
- **EN Short Description:** `Lightweight, open-source Windows 11 health audit, privacy, thermal monitor & safe cleanup. Never touches Defender, Firewall, UAC or Windows Update.`
- **TR Başlık:** `PulseWin11 — Windows 11 Denetim ve Temizlik`
- **TR Kısa Açıklama:** `Açık kaynaklı, hafif Windows 11 sağlık denetimi, gizlilik, termal izleme ve güvenli temizlik aracı. Defender, Firewall, UAC ve Windows Update'e asla dokunmaz.`
- **Privacy Policy URL:** `https://github.com/huseyinyalciinn/pulsewin11/blob/main/SECURITY.md`
- **Restricted Capability Justification (`runFullTrust`):** PulseWin11 is a local Windows 11 system audit, thermal telemetry, and opt-in registry backup/restore utility that requires standard desktop Win32 APIs and user-initiated elevation only when applying opt-in tweaks.
