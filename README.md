# ⚡ PulseWin11 v2.0 (KIZILELMA Otonom Sürüm) — Windows 11/10 Öz-Denetim, Termal Güç & Hızlandırma Merkezi

> **Tek `.exe` (~240 KB) · Kurulumsuz · Reklamsız · Hesapsız · %100 Açık Kaynak · 7/24 Otonom Otopilot + Manuel + Programlanabilir (CLI & If->Then) · Türkçe & English**
>
> 👨‍💻 **Hüseyin Yalçın tarafından geliştirilmiştir** · İletişim & Güncellemeler: **[@Huseyinyallcin](https://x.com/Huseyinyallcin)**
> 📦 **Direkt İndirme (`Tek Exe`):** **[PulseWin11.exe (v2.0.0 Release)](https://github.com/huseyinyalciinn/pulsewin11/releases/download/v2.0.0/PulseWin11.exe)**

![Öz-Denetim & Sağlık Skoru](screenshots/01_self_audit_dashboard.png)

**PulseWin11 (KIZILELMA Otonom Sürüm)**, Windows 10 ve Windows 11 cihazları klasik "tıkla-unut" hızlandırıcıların aksine **tıpkı insansız bir jet gibi kendi kendine denetleyen, karar veren ve iyileştiren** açık kaynaklı bir sistem & güvenlik merkezidir. Hem **manuel kontrol paneli** hem de **sistem tepsisinde (`System Tray`) 7/24 sessizce çalışan programlanabilir bir Otopilot** olarak görev yapar.

---

## 🌟 Klasik Hızlandırıcılardan (ve HFix Benzeri Araçlardan) Farkı Nedir?

| Özellik | Klasik Hızlandırıcılar / HFix | ⚡ PulseWin11 v2.0 (KIZILELMA Otonom) |
| :--- | :--- | :--- |
| **Çalışma Mimarisi** | Sadece manuel tıklama | **7/24 Otonom Otopilot (Sistem Tepsisi) + Manuel + CLI Otomasyon** |
| **Kendi Kendine Denetim** | Yok | **0–100 Sistem Sağlık Skoru (5 Eksenli Öz-Denetim + HTML Rapor + Auto-Heal)** |
| **Programlanabilirlik** | Sabit tek eşik | **`Eğer [Koşul] -> O Zaman [Eylem]` Kural Motoru + JSON Profil Paylaşımı + CLI** |
| **Güç & Laptop Termal** | `Alt sınır %100` kilidi (Boşta fan sesi ve *thermal throttling* yaratır) | **C-State Korumalı Termal Profiller (`Alt %5` uyku + `EPP 0/15/35` tam Turbo + Pil/AC geçişi)** |
| **RAM Temizliği** | Tüm süreçleri körlemesine boşaltır (Aktif pencere/oyunda takılma yapar) | **Ön Plan Korumalı (`Foreground-Safe` + `dwm`/`audiodg` korumalı) Akıllı Bellek Rahatlatma** |
| **Geri Alınabilirlik** | Yalnızca yavaş Sistem Geri Yükleme veya varsayılan tahmin | **Her Kayıt Defteri ve Servis değişikliği öncesi yerel JSON Snapshot ile birebir geri alma** |
| **DNS Değiştirme** | Körlemesine statik liste | **Canlı Ping (ms) Hız Testi ile hattınıza en hızlı DNS'i bulup uygulama** |
| **Disk Temizliği** | Sadece standart temp klasörleri | **Önizlemeli Çöp Temizliği (şifre/çerez korumalı) + `C:\` En Büyük Klasör Analizi** |
| **Güvenlik & Karantina** | Yalnızca imza kontrolü | **`WinVerifyTrust` Authenticode + SHA-256 Özeti + Geri Yüklenebilir Karantina + Defender** |

---

## 📸 Ekran Görüntüleri

### 1. Otonom Otopilot & Programlanabilir Kurallar (`If -> Then`)
![Otopilot ve Kurallar](screenshots/02_autopilot_programmable_rules.png)

### 2. Ön Plan Korumalı Akıllı RAM & Canlı Performans Grafikleri
![Akıllı RAM Koruma](screenshots/03_smart_ram_guard.png)

### 3. C-State Korumalı Laptop & Masaüstü Termal Güç Profilleri
![Termal Güç Profilleri](screenshots/04_laptop_thermal_power.png)

---

## 🚀 Başlıca 12 Modül

1. **★ Öz-Denetim & Sağlık Skoru (0–100):** Bellek, Termal/Güç, Disk, Güvenlik ve Telemetri eksenlerinde puanlama yapar; **Tek Tık Otonom İyileştir (`Auto-Heal`)** ile darboğazları saniyeler içinde giderir ve **HTML Denetim Raporu** üretir.
2. **⚙ Otopilot & Programlanabilir Kurallar:** *RAM > %86*, *Pilde/Fişte geçişi*, *Oyun/Ağır uygulama açılışı (`cs2, valorant, blender, premiere...`)*, *30 dakikalık periyodik öz-denetim*, *C: boş alan < 25 GB* veya kendi tanımladığınız özel kuralları arka planda otomatik yürütür.
3. **⚡ RAM & Akıllı Bellek:** Aktif pencereye dokunmadan arka plan süreçlerini ve `Standby List` önbelleğini temizler.
4. **❄ Güç & Laptop Termal:** `Sessiz & Serin`, `Akıllı Laptop Dengesi`, `Serin Performans` ve `Akıllı Tam Güç` modları + `%100` işlemci alt sınırı fan tuzağı düzeltici.
5. **🚀 Windows 11 Hızlandırma:** Windows 11 **Home** ve **Pro** uyumlu 34 telemetri, reklam, Copilot, Recall, Bing Başlat araması, Widget ve Edge arka plan ayarı (%100 JSON yedekli).
6. **🧹 Gereksiz Uygulamalar (Debloater):** Mağaza, Winget ve güvenliğe dokunmadan gömülü Microsoft bloatware paketlerini temizler.
7. **🌐 Ağ & Bağlantı İzleyici:** Hangi sürecin kaç adet aktif TCP/UDP bağlantısı açtığını ve uzak `IP:Port` uç noktalarını canlı gösterir.
8. **📊 Süreç İzleyici:** Canlı CPU %, RAM, Disk G/Ç ve kriptografik dijital imza doğrulaması.
9. **🚦 Başlangıç & Zamanlanmış Görevler:** Kayıt defteri, başlangıç klasörleri ve üçüncü taraf zamanlanmış görevlerin imzasız/şüpheli denetimi.
10. **🔧 Arka Plan Servisleri:** Telemetri, uzaktan erişim ve gereksiz servisleri JSON yedekli durdurma ve tek tıkla geri alma.
11. **💾 Disk & Büyük Klasör Analizi:** Önizlemeli önbellek temizliği + `C:\` diskinde en çok yer kaplayan klasörleri bulma.
12. **🛡 Risk Analizi, Canlı DNS Hız Testi & Onarım:** SHA-256 destekli süreç/IFEO/hosts taraması, geri yüklenebilir karantina, canlı ping ölçümlü DNS değiştirici ve `SFC` / `DISM` onarım araçları.

---

## 💻 Komut Satırı (CLI) & Görev Zamanlayıcı Otomasyonu

```powershell
PulseWin11.exe --tray          # Sistem tepsisinde sessiz 7/24 otonom koruma başlatır
PulseWin11.exe --auto-heal     # Tek komutla RAM + Termal + Önbellek + Önerilen ayarları iyileştirir
PulseWin11.exe --clean-ram     # Ön plan korumalı akıllı RAM temizliği yapar
PulseWin11.exe --clean-disk    # Güvenli geçici önbellekleri temizler
PulseWin11.exe --self-audit    # Konsola 0-100 Sistem Sağlık Skoru ve denetim çıktısı verir
```

---

## 🛠 Sıfır Bağımlılıkla Kaynaktan Derleme

Her Windows 10/11 bilgisayarın içindeki yerleşik derleyiciyle 2 saniyede derlenir:

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
```

---
## Kaynak ve Atıf (Credits & Attribution)

Bu proje, [Saffet Çelik (@saffetceliktr)](https://x.com/saffetceliktr) tarafından açık kaynak (MIT Lisansı) olarak paylaşılan Windows 11 optimizasyon aracının fikri ve özellik yaklaşımı incelenerek, olası kod/yapı benzerliklerine karşı orijinal telif hakkı ve MIT lisans bildirimi korunarak geliştirilmiştir.

## 👨‍💻 Geliştirici & İletişim

Bu açık kaynaklı yazılım **Hüseyin Yalçın** tarafından geliştirilmiştir.
* **X (Twitter):** [@Huseyinyallcin](https://x.com/Huseyinyallcin)
* **GitHub:** [github.com/huseyinyalciinn](https://github.com/huseyinyalciinn)
* **Lisans:** [MIT License](LICENSE)
