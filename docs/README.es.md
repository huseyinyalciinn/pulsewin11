<div align="center">

🌐 **Idioma / Language:** [🇹🇷 Türkçe](README.tr.md) | [🇬🇧 English](../README.md) | [🇩🇪 Deutsch](README.de.md) | [🇪🇸 Español](README.es.md) | [🇫🇷 Français](README.fr.md) | [🇸🇦 العربية](README.ar.md) | [🇷🇺 Русский](README.ru.md) | [🇨🇳 中文](README.zh.md) | [🇯🇵 日本語](README.ja.md)

# ⚡ PulseWin11

**Haz que Windows 10 y 11 sea más rápido, silencioso y limpio en un clic — un único `.exe` de código abierto de ~325 KB (o MSIX firmado por Microsoft Store), sin telemetría y con copias de seguridad para deshacer cambios.**

[![Microsoft Store](https://img.shields.io/badge/Microsoft%20Store-9MVJS0HL1HQ6-0078D4?logo=microsoft&logoColor=white)](https://apps.microsoft.com/detail/9MVJS0HL1HQ6)
[![Build](https://github.com/huseyinyalciinn/pulsewin11/actions/workflows/build.yml/badge.svg)](https://github.com/huseyinyalciinn/pulsewin11/actions/workflows/build.yml)
[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](../LICENSE)

[**🪟 Obtener en Microsoft Store**](https://apps.microsoft.com/detail/9MVJS0HL1HQ6) · [**⬇️ Descargar PulseWin11.exe**](https://github.com/huseyinyalciinn/pulsewin11/releases/latest/download/PulseWin11.exe) · [**🌐 Sitio Oficial**](https://huseyinyalciinn.github.io/pulsewin11/) · [**📦 Todas las versiones**](https://github.com/huseyinyalciinn/pulsewin11/releases)

</div>

![Ventana principal de PulseWin11](../screenshots/01_self_audit_dashboard.png)

## Qué hace

- **Informe de salud:** Analiza memoria, energía, disco, seguridad y ajustes (puntuación 0–100 y exportación HTML).
- **Perfiles de energía y ventilador:** Cuatro preajustes para los límites del procesador y preferencia energética de Windows.
- **Limpieza de RAM sin tirones:** Libera memoria en segundo plano sin tocar la ventana activa ni procesos del sistema.
- **Privacidad y ajustes de interfaz:** Reduce telemetría, anuncios, Copilot y búsqueda de Bing respaldando siempre el valor original.
- **Limpieza de disco:** Elimina archivos temporales, volcados de memoria, restos de actualizaciones y cachés (nunca toca cookies, contraseñas ni historial).
- **Inicio, servicios, procesos y red:** Muestra firmas digitales para desactivar solo lo que elijas.
- **Escaneo de riesgos y DNS:** Revisa procesos sin firma, IFEO y `hosts`; mide la latencia de servidores DNS.
- **Piloto automático:** Reglas "Si → Entonces" opcionales (**desactivado por defecto**).

## Modelo de seguridad

- **Cero telemetría:** No recopila datos. La única petición de red es la comprobación manual de versión en GitHub.
- **Respeta la seguridad de Windows:** No modifica Defender, Firewall, UAC ni Windows Update.
- **Pregunta y respalda primero:** Cada acción relevante pide confirmación y guarda los valores originales en `%LOCALAPPDATA%\PulseWin11\Snapshots`.
- **Cero dependencias externas:** Se compila con el compilador de C# incluido en Windows (`.\build.ps1`).

```powershell
# Instalación oficial desde Microsoft Store con WinGet (firmado, sin aviso de SmartScreen)
winget install 9MVJS0HL1HQ6 --source msstore

# Verifica SHA-256 del .exe portátil con SHA256SUMS.txt
Get-FileHash .\PulseWin11.exe -Algorithm SHA256
```

Más información: [SECURITY.md](../SECURITY.md) · [CONTRIBUTING.md](../CONTRIBUTING.md)

---

👨‍💻 **Desarrollado por Hüseyin Yalçın** · Licencia: [MIT](../LICENSE)
🌐 [yalcinailesi.org.tr](https://yalcinailesi.org.tr) · 𝕏 [@Huseyinyallcin](https://x.com/Huseyinyallcin) · 💻 [GitHub](https://github.com/huseyinyalciinn) · ✉️ [huseyinyalciinn@gmail.com](mailto:huseyinyalciinn@gmail.com)
