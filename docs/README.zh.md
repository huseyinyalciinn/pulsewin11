<div align="center">

🌐 **语言 / Language:** [🇹🇷 Türkçe](README.tr.md) | [🇬🇧 English](../README.md) | [🇩🇪 Deutsch](README.de.md) | [🇪🇸 Español](README.es.md) | [🇫🇷 Français](README.fr.md) | [🇸🇦 العربية](README.ar.md) | [🇷🇺 Русский](README.ru.md) | [🇨🇳 中文](README.zh.md) | [🇯🇵 日本語](README.ja.md)

# ⚡ PulseWin11

**一键让 Windows 10/11 更流畅、更安静、更清爽 —— 仅 ~325 KB 的单文件开源 `.exe`（或微软商店官方签名版），零遥测、支持完整快照撤销。**

[![Microsoft Store](https://img.shields.io/badge/Microsoft%20Store-9MVJS0HL1HQ6-0078D4?logo=microsoft&logoColor=white)](https://apps.microsoft.com/detail/9MVJS0HL1HQ6)
[![Build](https://github.com/huseyinyalciinn/pulsewin11/actions/workflows/build.yml/badge.svg)](https://github.com/huseyinyalciinn/pulsewin11/actions/workflows/build.yml)
[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](../LICENSE)

[**🪟 前往 Microsoft Store 获取**](https://apps.microsoft.com/detail/9MVJS0HL1HQ6) · [**⬇️ 下载 PulseWin11.exe**](https://github.com/huseyinyalciinn/pulsewin11/releases/latest/download/PulseWin11.exe) · [**🌐 官方网站**](https://huseyinyalciinn.github.io/pulsewin11/) · [**📦 所有版本**](https://github.com/huseyinyalciinn/pulsewin11/releases)

</div>

![PulseWin11 主界面](../screenshots/01_self_audit_dashboard.png)

## 核心功能

- **系统健康报告：** 扫描内存、电源、磁盘、安全与系统设置，生成 0–100 分数并支持导出 HTML 报告。
- **电源与散热配置：** 提供四种预设，直接调整 Windows 电源计划中的处理器上下限与能耗策略。
- **无卡顿内存清理：** 释放后台应用工作集，保护当前前台窗口与系统关键进程。
- **隐私与界面优化：** 调整遥测、广告、Copilot 和 Bing 搜索，修改前自动备份原值。
- **磁盘清理：** 清理临时文件、崩溃转储、更新残留和浏览器缓存（不触碰 Cookie、密码和历史记录）。
- **启动项、服务、进程与网络：** 显示数字签名，仅禁用你勾选的项目。
- **风险扫描与 DNS 测速：** 检测未签名进程、IFEO 和 `hosts` 文件；测试并切换低延迟 DNS。
- **自动巡航（Autopilot）：** 可选的“如果 → 那么”自动化规则（**默认关闭**）。

## 安全模型

- **零遥测：** 不收集任何数据；唯一的网络请求是手动点击更新时向 GitHub 查询版本。
- **绝不破坏 Windows 安全：** 不修改 Defender、防火墙、UAC 或 Windows Update。
- **先确认、先备份：** 关键操作均弹出明细确认框，并将原始注册表/服务值备份至 `%LOCALAPPDATA%\PulseWin11\Snapshots`。
- **零外部依赖：** 仅使用 Windows 内置的 .NET Framework 与 Win32 API，通过 `.\build.ps1` 即可源码编译。

```powershell
# 通过 WinGet 安装 Microsoft Store 官方签名版（无 SmartScreen 警告）
winget install 9MVJS0HL1HQ6 --source msstore

# 与发布页的 SHA256SUMS.txt 核对便携版 .exe 哈希值
Get-FileHash .\PulseWin11.exe -Algorithm SHA256
```

详情：[SECURITY.md](../SECURITY.md) · [CONTRIBUTING.md](../CONTRIBUTING.md)

---

👨‍💻 **由 Hüseyin Yalçın 开发** · 开源协议：[MIT](../LICENSE)
🌐 [yalcinailesi.org.tr](https://yalcinailesi.org.tr) · 𝕏 [@Huseyinyallcin](https://x.com/Huseyinyallcin) · 💻 [GitHub](https://github.com/huseyinyalciinn) · ✉️ [huseyinyalciinn@gmail.com](mailto:huseyinyalciinn@gmail.com)
