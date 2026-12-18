# Değişiklik Günlüğü

Bu dosya [Keep a Changelog](https://keepachangelog.com/tr/1.1.0/) biçimini izler. Sürüm numaraları [anlamsal sürümleme](https://semver.org/lang/tr/) kurallarına uyar.

## [Yayınlanmadı]

### Eklenenler

- **Windows 11 25H2/26H2 AI kalkanı** (`Raphire/Win11Debloat` `2026.12.09` ile uyumlu, MIT referans; anahtar adları ve değerleri upstream `Regfiles/*.reg` ile doğrulandı):
  - `ai_clicktodo_user`: Click to Do ekran analizini kapatır, Recall görev çubuğu sabitlemesini kaldırır (HKCU).
  - `ai_copilot_nudges`: Copilot PWA sabitlemesi, Taskbar Companion ve Copilot dürtmelerini gizler (HKCU).
  - `ai_recall_machine_policy`: Recall anlık görüntüleri, Click to Do, M365 Copilot kurulum ekranı ve Başlat web site önerilerini makine politikasıyla engeller (HKLM, yönetici gerekir).
  - `ai_start_webview2_off`: Başlat aramasında WebView2 katmanını kapatır (opt-in, yeniden başlatma gerekir).
- Tüm yeni ayarlar mevcut yedek/geri alma mekanizmasıyla geri alınabilir.

## [2.4.1] - 2026-12-13

Şeffaf doğrulama ve paket dağıtım hazırlıkları odaklı küçük bakım sürümü.

### Eklenenler

- `packaging/scoop/pulsewin11.json` Scoop paket manifesti (`checkver` ve `autoupdate` destekli).
- `README.md`, `docs/README.tr.md` ve `SECURITY.md` içine şeffaf VirusTotal doğrulama bağlantısı ve imzasız `.NET` sezgisel uyarı açıklaması.

## [2.4.0] - 2026-12-06

Güvenlik, güvenilirlik ve güvenli varsayılanlar odaklı kararlı sürüm (`v2.4.0-rc.1` üzerindeki son düzenlemelerle).

### Güvenlik

- Disk temizliği artık klasör bağlantılarına (junction) ve sembolik bağlantılara girmiyor. Önceden, geçici klasöre konan bir bağlantı temizliği başka klasörlere yönlendirebiliyordu.
- Servis geri yüklemede yedek dosyasından okunan ad, kurulu servis listesinde yoksa kullanılmıyor.
- Karantinadan geri yüklemede kayıt doğrulanıyor ve var olan bir dosyanın üzerine yazılmıyor.
- Sistem araçları (`sc.exe`, `powercfg.exe`, `powershell.exe` vb.) tam yolla başlatılıyor.
- Adında "update" geçen üçüncü taraf servisler artık "durdurulabilir" olarak önerilmiyor.
- PowerShell çağrılarından `-ExecutionPolicy Bypass` kaldırıldı.

### Değişenler

- **Otopilot varsayılan olarak kapalı.** Açıldığında tercih hatırlanır.
- Disk temizliğinde GPU Shader ve Windows Update önbellekleri isteğe bağlı (ön seçimsiz) hale getirildi; oyunlarda ilk açılış shader takılması önlenir.
- Plus paketi metni açık kaynak kod imzalama politikasıyla (SignPath) tam uyumlu hale getirildi; imzalı sürümler herkese ücretsiz sunulur.
- Uygulama kaldırma, servis durdurma, disk temizliği, karantina, profil içe aktarma ve tek tık iyileştirme öncesinde onay penceresi gösteriliyor.
- Kaldırılacak uygulamalar ve servisler ön seçili gelmiyor.
- `install.ps1` oturum açılışında başlatmayı yalnızca `-EnableAutostart` ile ekliyor.
- Bilinmeyen komut satırı seçeneği artık pencereyi açmıyor; yardım metnini yazdırıp `2` koduyla çıkıyor.
- Araç çağrılarındaki zaman aşımları gerçekten uygulanıyor; takılan araç sonlandırılıyor.

### Eklenenler

- Aynı oturumda tek kopya: ikinci başlatma, açık olan pencereyi öne getirir.
- `--help` ve `--version` seçenekleri; komut satırı çıktısı terminalde görünür.
- Hata günlüğü: `%LOCALAPPDATA%\PulseWin11\pulsewin11.log`.
- Pull request'lerde derleme ve Windows üzerinde çalıştırma testleri.

### Düzeltilenler

- Uygulama kaldırma, servis durdurma ve geri yükleme noktası oluşturma artık gerçek sonucu bildiriyor.
- Yedek dosyası yazılamazsa değişiklik uygulanmıyor; bozuk bir yedek dosyası üzerine yazılmadan önce kenara kopyalanıyor.
- Ayar dosyaları atomik olarak yazılıyor; yarıda kesilen bir yazma dosyayı bozmuyor.
- Geri almada kayıt defteri değerinin özgün türü korunuyor; yedeği olmayan ilke değerleri siliniyor.
- Başlangıç öğeleri devre dışı bırakılıp açıldığında değer türü korunuyor.
- Güncelleme denetimi yalnızca daha yüksek bir sürüm varsa bildirim gösteriyor.
- Pencere başlığı, güncelleme denetimi ve komut satırı çıktısı aynı sürüm numarasını kullanıyor.

## [2.3.0] - 2026-12-02

- Güncelleme denetimi, pil sağlığı raporu ve teknisyen raporu eklendi.
- Web sitesi ve ekran görüntüleri güncellendi.

## [2.2.0] - 2026-12-02

- Sekiz dilli arayüz altyapısı (Arapça için sağdan sola düzen), kayıt yolu önizlemesi ve paylaşılabilir skor kartı.

## [2.0.0] - 2026-11-27

- İlk açık kaynak sürüm.

[2.4.0]: https://github.com/huseyinyalciinn/pulsewin11/compare/v2.3.0...v2.4.0
[2.3.0]: https://github.com/huseyinyalciinn/pulsewin11/compare/v2.2.0...v2.3.0
[2.2.0]: https://github.com/huseyinyalciinn/pulsewin11/compare/v2.0.0...v2.2.0
[2.0.0]: https://github.com/huseyinyalciinn/pulsewin11/releases/tag/v2.0.0
