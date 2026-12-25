<div align="center">

🌐 **Dil / Language:** [🇹🇷 Türkçe](README.tr.md) | [🇬🇧 English](../README.md) | [🇩🇪 Deutsch](README.de.md) | [🇪🇸 Español](README.es.md) | [🇫🇷 Français](README.fr.md) | [🇸🇦 العربية](README.ar.md) | [🇷🇺 Русский](README.ru.md) | [🇨🇳 中文](README.zh.md) | [🇯🇵 日本語](README.ja.md)

# ⚡ PulseWin11

**Kasan, ısınan ve şişen Windows 10/11'i tek tıkla rahatlatın — telemetrisiz, tam geri alma yedekli ~325 KB tek açık kaynak `.exe` veya Microsoft imzalı Store paketi.**

[![Microsoft Store](https://img.shields.io/badge/Microsoft%20Store-9MVJS0HL1HQ6-0078D4?logo=microsoft&logoColor=white)](https://apps.microsoft.com/detail/9MVJS0HL1HQ6?hl=tr-TR&gl=TR)
[![Build](https://github.com/huseyinyalciinn/pulsewin11/actions/workflows/build.yml/badge.svg)](https://github.com/huseyinyalciinn/pulsewin11/actions/workflows/build.yml)
[![Release](https://img.shields.io/github/v/release/huseyinyalciinn/pulsewin11)](https://github.com/huseyinyalciinn/pulsewin11/releases/latest)
[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](../LICENSE)

[**🪟 Microsoft Store'dan İndir (İmzalı, SmartScreen Uyarısız)**](https://apps.microsoft.com/detail/9MVJS0HL1HQ6?hl=tr-TR&gl=TR) · [**⬇️ Taşınabilir `.exe` İndir**](https://github.com/huseyinyalciinn/pulsewin11/releases/latest/download/PulseWin11.exe) · [**🎬 60 sn YouTube Demo**](https://youtu.be/2fhcsi9lLJ8) · [**🌐 Resmi Web Sitesi**](https://huseyinyalciinn.github.io/pulsewin11/) · [**📦 Tüm Sürümler**](https://github.com/huseyinyalciinn/pulsewin11/releases) · [**📋 Değişiklik Günlüğü**](../CHANGELOG.md)

</div>

![PulseWin11 ana ekranı](../screenshots/01_self_audit_dashboard.png)

> Bu sayfa `main` dalını anlatır. Son kararlı sürümle arasındaki farklar için [CHANGELOG.md](../CHANGELOG.md) dosyasına bakın.

## Ne yapar

| Alan | Özellik |
| --- | --- |
| **Sağlık raporu** | Bellek, güç, disk, güvenlik ve ayar durumunu tarar; 0–100 arası puan ve bulgu listesi verir, HTML olarak dışa aktarır. |
| **Güç profilleri** | Windows güç planının işlemci alt/üst sınırı ve enerji tercihini dört hazır profille yönetir. |
| **Bellek** | Arka plandaki uygulamaların çalışma kümesini boşaltır; öndeki pencereye ve sistem süreçlerine dokunmaz. |
| **Gizlilik ve arayüz ayarları** | Telemetri, reklam, Copilot, Bing araması ve benzeri ayarları değiştirir; her değişiklikten önce özgün değer yedeklenir. |
| **Uygulama kaldırma** | Windows ile gelen seçili uygulamaları (Clipchamp, Haberler, Solitaire vb.) geçerli kullanıcıdan kaldırır. |
| **Disk temizliği** | Geçici dosyaları, çökme dökümlerini, güncelleme artıklarını ve tarayıcı önbelleklerini siler; çerezlere, parolalara ve geçmişe dokunmaz. |
| **Başlangıç ve servisler** | Açılış programlarını ve arka plan servislerini dijital imzalarıyla listeler; yalnızca seçtiklerinizi kapatır. |
| **Süreç ve ağ görünümü** | Çalışan süreçleri, kaynak kullanımlarını ve aktif ağ bağlantılarını gösterir. |
| **Risk taraması** | İmzasız çalışan süreçleri, IFEO kayıtlarını ve `hosts` dosyasını denetler; şüpheli dosyaları karantinaya alabilir. |
| **DNS** | Hazır DNS sunucuları arasında gecikme ölçer ve seçileni uygular. |
| **Otopilot** | "Eğer → O zaman" kurallarıyla yukarıdaki işlemleri otomatikleştirir. **Varsayılan olarak kapalıdır.** |

## Ne yapmaz

- İşlemciye hız aşırtma (overclock) yapmaz; yalnızca Windows'un güç ayarlarını değiştirir.
- `explorer.exe`, görev çubuğu veya çekirdek Windows kabuğunu değiştirmez.
- Donanım kaynaklı sorunları (ısınma, bitmiş pil, yavaş disk) çözmez.
- Bellek boşaltma kalıcı bir hız kazancı sağlamaz; Windows boş belleği zaten önbellek olarak kullanır.
- "Sessiz & Serin" profili fan sesini azaltırken tepe performansı da düşürür.
- Sağlıklı ve güncel bir sistemde fark küçük olabilir.

## Güvenlik modeli

- **Telemetri yok.** Hiçbir veri toplamaz. Tek ağ isteği, "Güncelleme" düğmesine bastığınızda GitHub'a yapılan sürüm sorgusudur.
- **Windows güvenliğine dokunmaz.** Defender, Güvenlik Duvarı, UAC ve Windows Update ayarlarını değiştiren kod yoktur.
- **Önce sorar.** Uygulama kaldırma, servis durdurma, disk temizliği, karantina, profil içe aktarma ve tek tık iyileştirme onay penceresiyle başlar; hiçbir öğe ön seçili gelmez.
- **Önce yedekler.** Kayıt defteri ve servis değişikliklerinde özgün değer `%LOCALAPPDATA%\PulseWin11\Snapshots` altına yazılmadan değişiklik uygulanmaz.
- **Gerçeği söyler.** İşlem sonuçları yeniden okunarak doğrulanır ("3/5 servis durduruldu").
- **Sıfır dış bağımlılık.** Yalnızca Windows ile gelen .NET Framework ve Win32 API'leri kullanılır.

### İndirdiğiniz dosyayı doğrulama

- **Microsoft Store (`9MVJS0HL1HQ6`) & WinGet:** Microsoft tarafından imzalanmış resmi MSIX paketidir; SmartScreen uyarısı olmadan kurulur:
  ```powershell
  winget install 9MVJS0HL1HQ6 --source msstore
  ```
- **Taşınabilir GitHub `.exe`:** Sürümler GitHub Actions üzerinde kaynak koddan şeffaf olarak derlenir. Taşınabilir `.exe` dosyası henüz bağımsız kod imzası taşımadığı için Windows SmartScreen ilk çalıştırmada uyarı gösterebilir.

```powershell
# SHA-256 değerini sürüm sayfasındaki SHA256SUMS.txt ile karşılaştırın
Get-FileHash .\PulseWin11.exe -Algorithm SHA256

# Derleme kanıtını doğrulayın (GitHub CLI gerekir)
gh attestation verify .\PulseWin11.exe --owner huseyinyalciinn
```

Ayrıntılar: [SECURITY.md](../SECURITY.md) · **VirusTotal (`v2.4.2`):** [66/67 temiz](https://www.virustotal.com/gui/file/6feb22fbc5ee07112ab010d3bf89e1839df98ea6cbca7e441936ca86b94fb432) · **VirusTotal (`v2.4.1`):** [66/69 temiz](https://www.virustotal.com/gui/file/e24056ecb06a9f50f82fb562962366063eea0306a49fde2737c527c08c70b141) · **VirusTotal (`v2.4.0`):** [66/69 temiz](https://www.virustotal.com/gui/file/da56bd406cc6179d0f7ebad68d240fe8e2d3dcca763c4bb3897a9293c234a135) *(Kaspersky, Bitdefender, ESET, Malwarebytes ve CrowdStrike temizdir; 3 sezgisel uyarı imzasız `.NET` dosyalarında sık görülen yanlış pozitiflerdir).*

## Komut satırı & kurulum

```text
PulseWin11.exe                Ana pencereyi açar
PulseWin11.exe --tray         Sistem tepsisinde başlar
PulseWin11.exe --self-audit   Sağlık puanını ve bulguları yazdırır (salt okunur)
PulseWin11.exe --clean-ram    Arka plan belleğini boşaltır
PulseWin11.exe --clean-disk   Geçici dosyaları ve önbellekleri kalıcı olarak siler
PulseWin11.exe --auto-heal    Bellek + disk temizliği + önerilen ayarlar (sormadan uygular)
PulseWin11.exe --version      Sürümü yazdırır
PulseWin11.exe --help         Seçenekleri listeler
```

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1                      # kaynaktan derler
powershell -ExecutionPolicy Bypass -File .\install.ps1                    # kısayolları oluşturur
powershell -ExecutionPolicy Bypass -File .\install.ps1 -EnableAutostart   # açılışta tepside başlatır
powershell -ExecutionPolicy Bypass -File .\uninstall.ps1                  # kaldırır
```

## Ekran görüntüleri

| Otopilot ve kurallar | Bellek | Güç profilleri |
| --- | --- | --- |
| ![Otopilot](../screenshots/02_autopilot_programmable_rules.png) | ![Bellek](../screenshots/03_smart_ram_guard.png) | ![Güç](../screenshots/04_laptop_thermal_power.png) |

## Sıkça Sorulan Sorular

**Windows 10'da çalışır mı?**  
Evet — PulseWin11 hem **Windows 10 (2004+ / Build 19041+)** hem de Windows 11 üzerinde çalışır (Microsoft Store `9MVJS0HL1HQ6` MSIX paketi ve taşınabilir `.exe` dahil). Sağlık denetimi, RAM temizliği, disk temizliği, güç profilleri, başlangıç/servis imza kontrolü ve risk taraması her ikisinde de aktiftir. Recall, Click to Do ve Copilot gibi yalnızca Windows 11'e özel ayarlar Windows 10'da etkisiz kalır ve JSON yedekleriyle güvenle geri alınabilir.

---

👨‍💻 **Hüseyin Yalçın tarafından geliştirilmiştir** · Lisans: [MIT](../LICENSE)
🌐 [yalcinailesi.org.tr](https://yalcinailesi.org.tr) · 𝕏 [@Huseyinyallcin](https://x.com/Huseyinyallcin) · 💻 [GitHub](https://github.com/huseyinyalciinn) · ✉️ [huseyinyalciinn@gmail.com](mailto:huseyinyalciinn@gmail.com)
