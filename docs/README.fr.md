<div align="center">

🌐 **Langue / Language:** [🇹🇷 Türkçe](README.tr.md) | [🇬🇧 English](../README.md) | [🇩🇪 Deutsch](README.de.md) | [🇪🇸 Español](README.es.md) | [🇫🇷 Français](README.fr.md) | [🇸🇦 العربية](README.ar.md) | [🇷🇺 Русский](README.ru.md) | [🇨🇳 中文](README.zh.md) | [🇯🇵 日本語](README.ja.md)

# ⚡ PulseWin11

**Rendez Windows 10 et 11 plus rapide, plus silencieux et plus propre en un clic — un seul `.exe` open source d'environ 325 Ko (ou MSIX signé Microsoft Store), sans télémétrie et avec sauvegardes de restauration.**

[![Microsoft Store](https://img.shields.io/badge/Microsoft%20Store-9MVJS0HL1HQ6-0078D4?logo=microsoft&logoColor=white)](https://apps.microsoft.com/detail/9MVJS0HL1HQ6)
[![Build](https://github.com/huseyinyalciinn/pulsewin11/actions/workflows/build.yml/badge.svg)](https://github.com/huseyinyalciinn/pulsewin11/actions/workflows/build.yml)
[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](../LICENSE)

[**🪟 Télécharger sur le Microsoft Store**](https://apps.microsoft.com/detail/9MVJS0HL1HQ6) · [**⬇️ Télécharger PulseWin11.exe**](https://github.com/huseyinyalciinn/pulsewin11/releases/latest/download/PulseWin11.exe) · [**🌐 Site Officiel**](https://huseyinyalciinn.github.io/pulsewin11/) · [**📦 Toutes les versions**](https://github.com/huseyinyalciinn/pulsewin11/releases)

</div>

![Fenêtre principale de PulseWin11](../screenshots/01_self_audit_dashboard.png)

## Fonctionnalités principales

- **Rapport de santé :** Analyse mémoire, alimentation, disque, sécurité et réglages (score 0–100, export HTML).
- **Profils d'alimentation & ventilation :** Quatre préréglages pour les limites CPU et la préférence énergétique de Windows.
- **Libération de RAM fluide :** Libère la mémoire en arrière-plan sans toucher à la fenêtre active ni aux processus système.
- **Confidentialité & réglages UI :** Réduit la télémétrie, les publicités, Copilot et Bing en sauvegardant toujours la valeur d'origine.
- **Nettoyage disque :** Supprime fichiers temporaires, vidages mémoire, résidus de mise à jour et caches navigateur (cookies, mots de passe et historique intacts).
- **Démarrage, services, processus & réseau :** Liste les éléments avec leurs signatures numériques.
- **Analyse de risques & DNS :** Vérifie processus non signés, IFEO et `hosts` ; mesure la latence DNS.
- **Pilote automatique :** Règles « Si → Alors » optionnelles (**désactivé par défaut**).

## Modèle de sécurité

- **Zéro télémétrie :** Aucune collecte de données. La seule requête réseau est la vérification manuelle de version sur GitHub.
- **Sécurité Windows intacte :** Aucun code ne modifie Defender, le pare-feu, l'UAC ou Windows Update.
- **Confirmation & sauvegarde avant action :** Chaque changement est confirmé et sauvegardé dans `%LOCALAPPDATA%\PulseWin11\Snapshots`.
- **Zéro dépendance externe :** Compilable avec le compilateur C# intégré à Windows (`.\build.ps1`).

```powershell
# Installation officielle depuis Microsoft Store via WinGet (signé, sans alerte SmartScreen)
winget install 9MVJS0HL1HQ6 --source msstore

# Vérifier le SHA-256 du .exe portable avec SHA256SUMS.txt
Get-FileHash .\PulseWin11.exe -Algorithm SHA256
```

Détails : [SECURITY.md](../SECURITY.md) · [CONTRIBUTING.md](../CONTRIBUTING.md)

---

👨‍💻 **Développé par Hüseyin Yalçın** · Licence : [MIT](../LICENSE)
🌐 [yalcinailesi.org.tr](https://yalcinailesi.org.tr) · 𝕏 [@Huseyinyallcin](https://x.com/Huseyinyallcin) · 💻 [GitHub](https://github.com/huseyinyalciinn) · ✉️ [huseyinyalciinn@gmail.com](mailto:huseyinyalciinn@gmail.com)
