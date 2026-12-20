<div align="center">

🌐 **Sprache / Language:** [🇹🇷 Türkçe](README.tr.md) | [🇬🇧 English](../README.md) | [🇩🇪 Deutsch](README.de.md) | [🇪🇸 Español](README.es.md) | [🇫🇷 Français](README.fr.md) | [🇸🇦 العربية](README.ar.md) | [🇷🇺 Русский](README.ru.md) | [🇨🇳 中文](README.zh.md) | [🇯🇵 日本語](README.ja.md)

# ⚡ PulseWin11

**Windows 10 & 11 mit einem Klick schneller, leiser und sauberer machen — eine einzige ~325 KB Open-Source-`.exe` (oder Microsoft-signiertes Store-MSIX) ohne Telemetrie und mit vollständigen Undo-Snapshots.**

[![Microsoft Store](https://img.shields.io/badge/Microsoft%20Store-9MVJS0HL1HQ6-0078D4?logo=microsoft&logoColor=white)](https://apps.microsoft.com/detail/9MVJS0HL1HQ6)
[![Build](https://github.com/huseyinyalciinn/pulsewin11/actions/workflows/build.yml/badge.svg)](https://github.com/huseyinyalciinn/pulsewin11/actions/workflows/build.yml)
[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](../LICENSE)

[**🪟 Im Microsoft Store laden**](https://apps.microsoft.com/detail/9MVJS0HL1HQ6) · [**⬇️ PulseWin11.exe herunterladen**](https://github.com/huseyinyalciinn/pulsewin11/releases/latest/download/PulseWin11.exe) · [**🌐 Offizielle Website**](https://huseyinyalciinn.github.io/pulsewin11/) · [**📦 Alle Releases**](https://github.com/huseyinyalciinn/pulsewin11/releases)

</div>

![PulseWin11 Hauptfenster](../screenshots/01_self_audit_dashboard.png)

## Funktionen im Überblick

- **System-Gesundheitsbericht:** Prüft RAM, Energieprofil, Speicher, Sicherheit und Einstellungen (0–100 Punkte, HTML-Export).
- **Energie- & Lüfterprofile:** Vier Presets für CPU-Grenzwerte und Energiepräferenz im Windows-Energieplan.
- **Intelligente RAM-Bereinigung:** Gibt Hintergrund-Arbeitsspeicher frei, ohne das aktive Fenster oder Systemprozesse anzutasten.
- **Datenschutz & UI-Tweaks:** Telemetrie, Werbung, Copilot und Bing-Suche anpassen — Originalwerte werden vorab gesichert.
- **Datenträgerbereinigung:** Entfernt temporäre Dateien, Absturzabbilder, Update-Reste und Browser-Caches (Cookies, Passwörter und Verlauf bleiben unberührt).
- **Autostart, Dienste, Prozesse & Netzwerk:** Listet Elemente samt digitaler Signatur auf.
- **Risiko-Scan & DNS-Benchmark:** Prüft unsignierte Prozesse, IFEO-Einträge und `hosts`; misst DNS-Latenz.
- **Autopilot:** „Wenn → Dann“-Automatisierungsregeln (**standardmäßig deaktiviert**).

## Sicherheitsmodell

- **Keine Telemetrie:** Keine Datenerfassung; die einzige Netzwerkanfrage ist die manuelle Versionsprüfung auf GitHub.
- **Windows-Sicherheit bleibt unberührt:** Kein Code ändert Defender, Firewall, UAC oder Windows Update.
- **Bestätigung & Backup zuerst:** Vor jeder Änderung werden ein Bestätigungsdialog gezeigt und Originalwerte unter `%LOCALAPPDATA%\PulseWin11\Snapshots` gespeichert.
- **Keine externen Abhängigkeiten:** Kompilierbar mit dem in Windows integrierten C#-Compiler (`.\build.ps1`).

```powershell
# Offizielle Microsoft Store-Installation per WinGet (signiert, ohne SmartScreen-Warnung)
winget install 9MVJS0HL1HQ6 --source msstore

# SHA-256 der portablen .exe gegen SHA256SUMS.txt prüfen
Get-FileHash .\PulseWin11.exe -Algorithm SHA256
```

Weitere Details: [SECURITY.md](../SECURITY.md) · [CONTRIBUTING.md](../CONTRIBUTING.md)

---

👨‍💻 **Entwickelt von Hüseyin Yalçın** · Lizenz: [MIT](../LICENSE)
🌐 [yalcinailesi.org.tr](https://yalcinailesi.org.tr) · 𝕏 [@Huseyinyallcin](https://x.com/Huseyinyallcin) · 💻 [GitHub](https://github.com/huseyinyalciinn) · ✉️ [huseyinyalciinn@gmail.com](mailto:huseyinyalciinn@gmail.com)
