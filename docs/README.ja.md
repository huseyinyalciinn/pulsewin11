<div align="center">

🌐 **言語 / Language:** [🇹🇷 Türkçe](README.tr.md) | [🇬🇧 English](../README.md) | [🇩🇪 Deutsch](README.de.md) | [🇪🇸 Español](README.es.md) | [🇫🇷 Français](README.fr.md) | [🇸🇦 العربية](README.ar.md) | [🇷🇺 Русский](README.ru.md) | [🇨🇳 中文](README.zh.md) | [🇯🇵 日本語](README.ja.md)

# ⚡ PulseWin11

**Windows 10 / 11 をワンクリックで軽快・静音・クリーンに — テレメトリゼロ・復元スナップショット付きの約 325 KB 単一オープンソース `.exe`（または Microsoft Store 署名済みパッケージ）。**

[![Microsoft Store](https://img.shields.io/badge/Microsoft%20Store-9MVJS0HL1HQ6-0078D4?logo=microsoft&logoColor=white)](https://apps.microsoft.com/detail/9MVJS0HL1HQ6)
[![Build](https://github.com/huseyinyalciinn/pulsewin11/actions/workflows/build.yml/badge.svg)](https://github.com/huseyinyalciinn/pulsewin11/actions/workflows/build.yml)
[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](../LICENSE)

[**🪟 Microsoft Store で入手**](https://apps.microsoft.com/detail/9MVJS0HL1HQ6) · [**⬇️ PulseWin11.exe をダウンロード**](https://github.com/huseyinyalciinn/pulsewin11/releases/latest/download/PulseWin11.exe) · [**🌐 公式サイト**](https://huseyinyalciinn.github.io/pulsewin11/) · [**📦 全リリース**](https://github.com/huseyinyalciinn/pulsewin11/releases)

</div>

![PulseWin11 メイン画面](../screenshots/01_self_audit_dashboard.png)

## 主な機能

- **システム診断レポート:** メモリ・電源・ディスク・セキュリティ・設定をスキャンし、0〜100 点のスコアと HTML レポートを出力します。
- **電源・静音プロファイル:** Windows 電源プランの CPU 上下限と省電力設定を 4 つのプリセットで切り替えます。
- **安全なメモリ解放:** アクティブウィンドウやシステムプロセスを除外し、バックグラウンドアプリのメモリのみを解放します。
- **プライバシー & UI 設定:** テレメトリ・広告・Copilot・Bing 検索を調整。変更前に元の値を自動バックアップします。
- **ディスククリーンアップ:** 一時ファイル・クラッシュダンプ・更新残骸・ブラウザキャッシュを削除（Cookie・パスワード・履歴は保護）。
- **スタートアップ・サービス・プロセス・ネットワーク:** デジタル署名付きで一覧表示し、選択したものだけを無効化できます。
- **リスクスキャン & DNS 計測:** 未署名プロセス・IFEO・`hosts` を検査し、DNS 応答速度を計測して適用します。
- **オートパイロット:** 「条件 → 実行」の自動化ルール（**デフォルトでは無効**）。

## セキュリティ設計

- **テレメトリ完全ゼロ:** データ収集なし。唯一の通信は手動アップデート確認時の GitHub API 問い合わせのみです。
- **Windows セキュリティに不干渉:** Defender・ファイアウォール・UAC・Windows Update は一切変更しません。
- **事前確認とスナップショット:** 変更前に確認ダイアログを表示し、元の値を `%LOCALAPPDATA%\PulseWin11\Snapshots` へ保存します。
- **外部依存ゼロ:** Windows 標準の C# コンパイラ（`.\build.ps1`）だけでソースからビルド可能です。

```powershell
# WinGet 経由で Microsoft Store 公式署名版をインストール（SmartScreen 警告なし）
winget install 9MVJS0HL1HQ6 --source msstore

# リリースページの SHA256SUMS.txt とポータブル .exe を照合
Get-FileHash .\PulseWin11.exe -Algorithm SHA256
```

詳細: [SECURITY.md](../SECURITY.md) · [CONTRIBUTING.md](../CONTRIBUTING.md)

---

👨‍💻 **開発者: Hüseyin Yalçın** · ライセンス: [MIT](../LICENSE)
🌐 [yalcinailesi.org.tr](https://yalcinailesi.org.tr) · 𝕏 [@Huseyinyallcin](https://x.com/Huseyinyallcin) · 💻 [GitHub](https://github.com/huseyinyalciinn) · ✉️ [huseyinyalciinn@gmail.com](mailto:huseyinyalciinn@gmail.com)
