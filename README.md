# PulseWin11

Windows 10 ve 11 için açık kaynak sistem bakım aracı: sistem sağlık raporu, güç profilleri, gizlilik ayarları, disk temizliği ve isteğe bağlı otomasyon kuralları. Tek bir `.exe` dosyasıdır, kurulum ve hesap gerektirmez, veri toplamaz.

[![Build](https://github.com/huseyinyalciinn/pulsewin11/actions/workflows/build.yml/badge.svg)](https://github.com/huseyinyalciinn/pulsewin11/actions/workflows/build.yml)
[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](LICENSE)

**İndir:** [PulseWin11.exe (son kararlı sürüm)](https://github.com/huseyinyalciinn/pulsewin11/releases/latest/download/PulseWin11.exe) · [Tüm sürümler](https://github.com/huseyinyalciinn/pulsewin11/releases) · [English](README.en.md)

![PulseWin11 ana ekranı](screenshots/01_self_audit_dashboard.png)

> Bu sayfa `main` dalını anlatır. Son kararlı sürümle arasındaki farklar için [CHANGELOG.md](CHANGELOG.md) dosyasına bakın.

## Ne yapar

| Alan | Özellik |
| --- | --- |
| Sağlık raporu | Bellek, güç, disk, güvenlik ve ayar durumunu tarar; 0–100 arası bir puan ve bulgu listesi verir. HTML rapor olarak dışa aktarılabilir. |
| Güç profilleri | Windows güç planının işlemci alt/üst sınırı ve enerji tercihi ayarlarını dört hazır profille değiştirir. |
| Bellek | Arka plandaki uygulamaların çalışma kümesini boşaltır; öndeki pencereye ve sistem süreçlerine dokunmaz. |
| Gizlilik ve arayüz ayarları | Telemetri, reklam, Copilot, Bing araması ve benzeri ayarları kayıt defterinden değiştirir. Her değişiklikten önce özgün değer yedeklenir. |
| Uygulama kaldırma | Windows ile gelen bazı uygulamaları (Clipchamp, Haberler, Solitaire vb.) geçerli kullanıcıdan kaldırır. |
| Disk temizliği | Geçici dosyaları, çökme dökümlerini, güncelleme artıklarını ve tarayıcı önbelleklerini siler. Çerezlere, parolalara ve geçmişe dokunmaz. |
| Başlangıç ve servisler | Açılışta çalışan programları ve arka plan servislerini dijital imzalarıyla listeler; seçtiklerinizi kapatır. |
| Süreç ve ağ görünümü | Çalışan süreçleri, kaynak kullanımlarını ve ağ bağlantılarını gösterir. |
| Risk taraması | İmzasız çalışan süreçleri, IFEO kayıtlarını ve hosts dosyasını denetler; dosyaları karantinaya alabilir. |
| DNS | Hazır DNS sunucuları arasında gecikme ölçer ve seçileni uygular. |
| Otopilot | "Eğer → O zaman" kurallarıyla yukarıdaki işlemleri otomatikleştirir. **Varsayılan olarak kapalıdır.** |

## Ne yapmaz

- İşlemciye hız aşırtma (overclock) yapmaz; yalnızca Windows'un güç ayarlarını değiştirir.
- Donanım kaynaklı sorunları (ısınma, bitmiş pil, yavaş disk) çözmez.
- Bellek boşaltma kalıcı bir hız kazancı sağlamaz; Windows boş belleği zaten önbellek olarak kullanır.
- "Sessiz & Serin" profili fan sesini azaltırken tepe performansı da düşürür.
- Sağlıklı ve güncel bir sistemde fark küçük olabilir.

## Güvenlik modeli

- **Telemetri yok.** Program hiçbir veri göndermez. Tek ağ isteği, "Güncelleme" düğmesine bastığınızda GitHub'a yapılan sürüm sorgusudur.
- **Windows güvenliğine dokunmaz.** Defender, Güvenlik Duvarı, UAC ve Windows Update ayarlarını değiştiren kod yoktur.
- **Önce sorar.** Uygulama kaldırma, servis durdurma, disk temizliği, karantina, profil içe aktarma ve tek tık iyileştirme, ne yapılacağını listeleyen bir onay penceresiyle başlar. Hiçbir öğe ön seçili gelmez.
- **Önce yedekler.** Kayıt defteri ve servis değişikliklerinde özgün değer `%LOCALAPPDATA%\PulseWin11\Snapshots` altına yazılmadan değişiklik uygulanmaz.
- **Gerçeği söyler.** İşlem sonuçları yeniden okunarak doğrulanır; "3/5 servis durduruldu" gibi gerçek sayı gösterilir.
- **Bağımlılık yok.** Yalnızca Windows ile gelen .NET Framework ve Win32 API'leri kullanılır.

### Geri alınabilen ve alınamayan değişiklikler

| Değişiklik | Program içinden geri alınır mı? |
| --- | --- |
| Kayıt defteri ayarları | Evet |
| Servis başlangıç türü | Evet |
| Başlangıç öğeleri | Evet |
| Karantinaya alınan dosya | Evet (son dosya) |
| Güç planı ayarları | Hayır; Windows güç ayarlarından düzeltilir |
| DNS sunucuları | Hayır; "Otomatik (DHCP)" seçeneği ile sıfırlanır |
| Kaldırılan uygulamalar | Hayır; Microsoft Store'dan yeniden kurulur |
| Silinen dosyalar | Hayır |

Büyük değişikliklerden önce programdaki **Geri Yükleme Noktası** düğmesini kullanın.

### İndirdiğiniz dosyayı doğrulama

Sürümler GitHub Actions üzerinde kaynak koddan derlenir. Dosyalar **henüz dijital olarak imzalanmıyor**; bu yüzden Windows SmartScreen ilk çalıştırmada uyarı gösterir.

```powershell
# SHA-256 değerini sürüm sayfasındaki SHA256SUMS.txt ile karşılaştırın
Get-FileHash .\PulseWin11.exe -Algorithm SHA256

# Derleme kanıtını doğrulayın (GitHub CLI gerekir)
gh attestation verify .\PulseWin11.exe --owner huseyinyalciinn
```

Ayrıntılar: [SECURITY.md](SECURITY.md)

## Kullanım

`PulseWin11.exe` dosyasını çalıştırmak yeterlidir. Kayıt defterinin sistem bölümünü, servisleri ve DNS'i değiştiren işlemler için program yönetici olarak yeniden başlatılabilir.

### Komut satırı

```
PulseWin11.exe                Ana pencereyi açar
PulseWin11.exe --tray         Sistem tepsisinde başlar
PulseWin11.exe --self-audit   Sağlık puanını ve bulguları yazdırır (hiçbir şeyi değiştirmez)
PulseWin11.exe --clean-ram    Arka plan belleğini boşaltır
PulseWin11.exe --clean-disk   Geçici dosyaları ve önbellekleri kalıcı olarak siler
PulseWin11.exe --auto-heal    Bellek + disk temizliği + önerilen ayarlar (sormadan uygular)
PulseWin11.exe --version      Sürümü yazdırır
PulseWin11.exe --help         Seçenekleri listeler
```

Komut satırı kipleri onay penceresi göstermez. Çıkış kodu `0` başarı, `2` bilinmeyen seçenektir.

### Kalıcı kurulum (isteğe bağlı)

```powershell
powershell -ExecutionPolicy Bypass -File .\install.ps1                    # kısayolları oluşturur
powershell -ExecutionPolicy Bypass -File .\install.ps1 -EnableAutostart   # oturum açılışında tepside başlatır
powershell -ExecutionPolicy Bypass -File .\uninstall.ps1                  # kaldırır
```

`uninstall.ps1` yalnızca programı kaldırır. Uygulanmış ayarları geri almak için önce program içindeki "Geri Al" düğmelerini kullanın.

## Diller

Arayüz Türkçe ve İngilizce olarak eksiksizdir. Arapça, Almanca, İspanyolca, Fransızca, Rusça ve Çince çevirileri şimdilik ana menü ve başlıkları kapsar; kalan metinler İngilizce görünür. Çeviri katkıları memnuniyetle karşılanır.

## Ekran görüntüleri

| Otopilot ve kurallar | Bellek | Güç profilleri |
| --- | --- | --- |
| ![Otopilot](screenshots/02_autopilot_programmable_rules.png) | ![Bellek](screenshots/03_smart_ram_guard.png) | ![Güç](screenshots/04_laptop_thermal_power.png) |

## Kaynaktan derleme

Ek bir araç gerekmez; Windows ile gelen C# derleyicisi kullanılır.

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
```

Her pull request GitHub Actions üzerinde derlenir ve derlenen program bir Windows makinesinde çalıştırılarak denenir (komut satırı, ana pencere, tepsi kipi ve disk temizliğinin klasör bağlantılarını izlemediğini doğrulayan test). Ayrıntılar: [CONTRIBUTING.md](CONTRIBUTING.md)

## Yol haritası

- Sürümlerin dijital olarak imzalanması
- Yönetici işlemlerinin okuduğu yedeklerin korumalı bir konuma taşınması
- Güç planı ve DNS değişikliklerinin de geri alınabilir olması
- Kalan altı dilin çevirisinin tamamlanması
- Birim testleri

## Katkı ve lisans

Hata bildirimleri ve katkılar için [CONTRIBUTING.md](CONTRIBUTING.md) dosyasına bakın. Güvenlik açıklarını [SECURITY.md](SECURITY.md) dosyasındaki yolla bildirin.

Geliştirici: Hüseyin Yalçın ([@Huseyinyallcin](https://x.com/Huseyinyallcin)) · Lisans: [MIT](LICENSE)
