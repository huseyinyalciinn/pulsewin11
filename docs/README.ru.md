<div align="center">

🌐 **Язык / Language:** [🇹🇷 Türkçe](README.tr.md) | [🇬🇧 English](../README.md) | [🇩🇪 Deutsch](README.de.md) | [🇪🇸 Español](README.es.md) | [🇫🇷 Français](README.fr.md) | [🇸🇦 العربية](README.ar.md) | [🇷🇺 Русский](README.ru.md) | [🇨🇳 中文](README.zh.md) | [🇯🇵 日本語](README.ja.md)

# ⚡ PulseWin11

**Ускорьте, очистите и сделайте тише Windows 10 и 11 в один клик — один открытый `.exe` файл (~325 КБ) или подписанный пакет Microsoft Store, без телеметрии и с полными снимками отката.**

[![Microsoft Store](https://img.shields.io/badge/Microsoft%20Store-9MVJS0HL1HQ6-0078D4?logo=microsoft&logoColor=white)](https://apps.microsoft.com/detail/9MVJS0HL1HQ6)
[![Build](https://github.com/huseyinyalciinn/pulsewin11/actions/workflows/build.yml/badge.svg)](https://github.com/huseyinyalciinn/pulsewin11/actions/workflows/build.yml)
[![Release](https://img.shields.io/github/v/release/huseyinyalciinn/pulsewin11)](https://github.com/huseyinyalciinn/pulsewin11/releases/latest)
[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](../LICENSE)

[**🪟 Скачать в Microsoft Store**](https://apps.microsoft.com/detail/9MVJS0HL1HQ6) · [**⬇️ Скачать PulseWin11.exe**](https://github.com/huseyinyalciinn/pulsewin11/releases/latest/download/PulseWin11.exe) · [**🌐 Официальный сайт**](https://huseyinyalciinn.github.io/pulsewin11/) · [**📦 Все релизы**](https://github.com/huseyinyalciinn/pulsewin11/releases) · [**📋 История изменений**](../CHANGELOG.md)

</div>

![Главное окно PulseWin11](../screenshots/01_self_audit_dashboard.png)

## Основные возможности

- **Отчёт о здоровье системы:** Проверяет ОЗУ, профиль питания, диск, безопасность и параметры Windows; выставляет оценку 0–100 и экспортирует HTML-отчёт.
- **Профили питания и охлаждения:** Четыре пресета для минимального/максимального состояния ЦП и энергоэффективности (C-State 5% в простое против постоянного шума кулера).
- **Умная очистка ОЗУ:** Освобождает рабочий набор фоновых программ, не затрагивая активное окно, звук и критические системные процессы.
- **Приватность и UI-твики:** Отключение телеметрии, рекламы, Copilot, Recall, Click to Do и поиска Bing — исходные значения предварительно сохраняются в JSON.
- **Очистка диска:** Удаляет временные файлы, дампы сбоев и кэш браузеров, не трогая cookie, пароли и историю.
- **Автозагрузка, службы, процессы и сеть:** Отображает цифровые подписи и сетевые соединения; позволяет отключать только выбранные элементы.
- **Проверка угроз и DNS:** Проверяет неподписанные процессы, IFEO, файл `hosts` и измеряет задержку DNS-серверов.
- **Автопилот:** Правила автоматизации «Если → То» (**отключён по умолчанию**).

## Модель безопасности

- **Ноль телеметрии:** Никакого сбора данных; единственный сетевой запрос — ручная проверка обновлений через GitHub API.
- **Безопасность Windows неприкосновенна:** Программа не изменяет Windows Defender, брандмауэр, UAC или Центр обновления Windows.
- **Сначала подтверждение и бэкап:** Перед изменением реестра или служб оригинальное значение сохраняется в `%LOCALAPPDATA%\PulseWin11\Snapshots`.
- **Ноль внешних зависимостей:** Собирается встроенным компилятором C# в Windows (`.\build.ps1`).

```powershell
# Официальная установка из Microsoft Store через WinGet (с подписью Microsoft, без SmartScreen)
winget install 9MVJS0HL1HQ6 --source msstore

# Сверить SHA-256 портативного .exe с SHA256SUMS.txt на странице релиза
Get-FileHash .\PulseWin11.exe -Algorithm SHA256

# Проверить криптографическое подтверждение сборки (требуется GitHub CLI)
gh attestation verify .\PulseWin11.exe --owner huseyinyalciinn
```

Подробнее: [SECURITY.md](../SECURITY.md) · [CONTRIBUTING.md](../CONTRIBUTING.md)

---

👨‍💻 **Разработчик: Hüseyin Yalçın** · Лицензия: [MIT](../LICENSE)
🌐 [yalcinailesi.org.tr](https://yalcinailesi.org.tr) · 𝕏 [@Huseyinyallcin](https://x.com/Huseyinyallcin) · 💻 [GitHub](https://github.com/huseyinyalciinn) · ✉️ [huseyinyalciinn@gmail.com](mailto:huseyinyalciinn@gmail.com)
