# Değişiklik Günlüğü

Bu dosya [Keep a Changelog](https://keepachangelog.com/tr/1.1.0/) biçimini izler. Sürüm numaraları [anlamsal sürümleme](https://semver.org/lang/tr/) kurallarına uyar.

## [Unreleased]

### Eklenenler

- **4 Teknik SEO Rehberi (`docs/guides/` + `docs/sitemap.xml` + `docs/index.html`):** Windows 11 Recall & Click to Do politikaları, C-State sessiz fan soğutması, ön plan korumalı RAM rahatlatma ve NTFS junction güvenli disk temizliği rehberleri yayınlandı.
- **`DeflateStream` sıkıştırmalı 8 dil UI sözlüğü (`src/LocalizationTable.cs`):** 76 UI/rehber/geri bildirim anahtarı 8 dilde (`tr/en/ar/de/es/fr/ru/zh`) ham RVA bayt dizisi olarak sıkıştırılıp gömüldü; `PulseWin11.exe` boyutu `358.5 KB`'den `335 KB` bandına indirildi ve 3 adımlı rehber ile geri bildirim penceresi tüm 8 dile taşındı.
- **Sade Mod (`6 ⇄ 13` sekme) & 3 Adımlı Başlangıç Rehberi (`❓ Rehber`):** İlk açılışta yalnızca en temel 6 araç görünür (tek tıkla `Tüm Araçlar (13)` açılır); atlanabilir ve istenildiği an üst çubuktan tekrar açılabilen 3 adımlı interaktif rehber ve sade "Ne Yapmalıyım?" koç satırı eklendi.
- **Sıfır-GitHub 1-Dokunuş Geri Bildirim (`💬 Geri Bildirim`):** Kullanıcılar üyelik veya GitHub hesabı olmadan doğrudan öneri/hata/yorum gönderebilir (sıfır arka plan telemetrisi; çevrimdışı kuyruk destekli; `SECURITY.md` güncellendi).
- **Windows 10/11 `MinOsBuild` filtresi (`22000` / `26100`):** `OptimizerEngine.GetApplicableTweaks()` artık Windows 10 (Build < 22000) cihazlarda Windows 11'e özel Recall, Click to Do, Copilot görev çubuğu/dürtme, Widgets (`TaskbarDa`) ve `TaskbarEndTask` ayarlarını sağlık puanı paydasından (`recTotal`), Tab 4 listesinden ve Tek Tık İyileştirme'den otomatik hariç tutar; geri alma (`Undo All`) tüm 40 kuralı korumaya devam eder.
- **Sıfır-NuGet C# 5.0 birim test zırhı (`tests/PulseWin11.Tests.cs` + `test.ps1` + CI):** 40 kayıt defteri kuralı & kırmızı çizgi koruması, `MinOsBuild` filtrelemesi, izole `HKCU` uygula/geri al simetrisi, atomik JSON & `.corrupt-*` kurtarma, HTML `SecurityElement.Escape` XSS kaçışı, 8 dil tutarlılığı ve izole NTFS junction güvenliği `/warnaserror+` ile doğrulanır ve `.github/workflows/build.yml` içinde her PR'da otomatik koşar.

### Düzeltilenler

- **8 dilde CLI referans bloğu (`cli_ref_block`):** Tab 1 Otopilot ekranındaki alt CLI kutusu yorumları 8 dilin tamamına (`tr/en/ar/de/es/fr/ru/zh`) lokalize edildi ve `screenshots/02_autopilot_programmable_rules.png` yenilendi.
- **Canlı Windows animasyon ayarı dinleyicisi:** `WinterHeaderSnowOverlay` artık `SystemParameters.StaticPropertyChanged` (`ClientAreaAnimation`) olayını dinleyip `Dispose()` içinde temizce ayrılır.

## [2.4.3] - 2026-12-25

### Eklenenler

- **Kış atmosferi (mevsimsel, isteğe bağlı):** `docs/winter-snow.js` (`arctic-dark` tema, 1 Aralık – 28/29 Şubat otomatik sezon kilidi, tek tık `❄️`) ve WPF üst çubuğu için saf C# 5.0 `src/WinterHeaderSnow.cs` (dondurulmuş fırçalar, `SystemParameters.ClientAreaAnimation` uyumu, ağır işlerde otomatik duraklatma).
- **Windows 10 (2004+ / Build 19041+) SSS:** Gerçek kullanıcı geri bildirimi üzerine `README.md`, `docs/README.tr.md` ve `docs/index.html` (9 dil) içine Windows 10 uyumluluk ve çekirdek kabuğa (`explorer.exe`) dokunmama açıklamaları eklendi.

### Düzeltilenler

- **Kenar çubuğu & vitrin yakalama (`--capture-showcase`):** Sol üst başlık taşması giderildi (`⚡ PulseWin11` / lokalize alt başlık), dil parametresi + tam izole `_showcaseReadOnly` (yapıcıdan itibaren host `config.json` ve `automation_rules.json` dosyalarına yazmaz, `Autopilot: OFF` ve tepsi ipucu tutarlı) ve deterministik hazır bekleme eklendi; Çince `autopilot_off` simgesi (`●` → `○`) düzeltildi ve `screenshots/01..04_*.png` yenilendi.
- **MSIX manifest regex düzeltmesi:** `packaging/msix/build-msix.ps1` içinde `(?<=\s)Version=` lookbehind ile `MinVersion="10.0.19041.0"` korunuyor (`Version="2.4.3.0"`).
- **BOM-siz `SHA256SUMS.txt`:** `.github/workflows/release.yml` artık `SHA256SUMS.txt` dosyasını UTF-8 BOM olmadan yazıyor (`sha256sum -c` çapraz platform uyumu).

## [2.4.2] - 2026-12-19

### Eklenenler

- **Windows 11 25H2/26H2 AI kalkanı** (`Raphire/Win11Debloat` `2026.12.09` ile uyumlu, MIT referans; anahtar adları ve değerleri upstream `Regfiles/*.reg` ile doğrulandı):
  - `ai_clicktodo_user`: Click to Do ekran analizini kapatır, Recall görev çubuğu sabitlemesini kaldırır (HKCU).
  - `ai_copilot_nudges`: Copilot PWA sabitlemesi, Taskbar Companion ve Copilot dürtmelerini gizler (HKCU).
  - `ai_recall_machine_policy`: Recall anlık görüntüleri, Click to Do ve M365 Copilot kurulum sabitleme ekranını makine politikasıyla engeller (HKLM, yönetici gerekir).
  - `priv_getstarted_policy` ve `priv_start_websites_policy`: Başlarken tanıtımı (`DisableGetStarted`) ve Başlat web önerileri (`HideRecommendedPersonalizedSites`) anahtarları `ai_recall_machine_policy` içinden ayrı ayarlara bölündü (HKLM).
  - `ai_start_webview2_off`: Başlat aramasında WebView2 katmanını kapatır (opt-in, yeniden başlatma gerekir; yedek yoksa geri almada anahtarı temiz siler `DeleteOnUndoIfNoSnapshot = true`).
- `build.ps1` içine repo kökünü kirletmeden derleme almak için isteğe bağlı `-OutputDir` parametresi eklendi (varsayılan davranış değişmedi).
- `SECURITY.md` içine SignPath Foundation uyumlu **Code Signing Policy** (roller, 2FA, gizlilik beyanı) ve `v2.4.1` VirusTotal doğrulama bağlantısı eklendi.
- `docs/README.ru.md` eklendi ve tüm README dil çubukları `ru`/`ja` dahil tam uyumlu hale getirildi.
- `wscapi.dll` (`WscGetSecurityProviderHealth`) ile 3. parti antivirüsler için **salt okunur** güvenlik merkezi algılaması eklendi (Defender dışı AV kurulu sistemlerde yanlış alarm önlenir).
- Sistem tepsisi menüsü, tepsi ipuçları ve paylaşılabilir PNG skor kartı metinleri `Loc.T` / `Loc.K` sözlüğüyle 8 dilin tamamına (`tr/en/ar/de/es/fr/ru/zh`) taşındı.

### Düzeltilenler

- **Tab 4 şeffaflığı:** Çoklu aksiyonlu ayarların yalnızca `Actions[0]` öğesi yerine tüm kayıt defteri yolları alt alta listelenir hale getirildi.
- **UI thread donma & GPU pil koruması:** `HardwareMonitor` içindeki `nvidia-smi.exe` ve `powercfg.exe` çağrıları zaman aşımlı arka plan `Task`'larına taşındı, UI güncellemesi `Dispatcher` ile ayrıştırıldı ve NVIDIA GPU yoksa `nvidia-smi` sorgusu tamamen atlandı.
- **HTML rapor güvenliği:** `ExportHtmlHealthReport` ve `ExportTechnicianCustomerReport` içine `SecurityElement.Escape` uygulandı.
- **Derleyici uyarısı `CS0414`:** `_allowRealExit` alanı `OnClosing` içinde anlamlı hale getirildi (Otopilot aktifken tepsiye küçültür; 0 derleyici uyarısı).
- **Sürüm, lisans & boyut tutarlılığı:** `docs/index.html` ve uygulama içi ticari katman metinleri kaldırılıp `Ücretsiz & MIT · GitHub Sponsors (yakında)` ile değiştirildi; `docs/index.html` JSON-LD `2.4.1` yapıldı; `packaging/scoop/pulsewin11.json` `v2.4.1` SHA-256 değerine güncellendi; PNG skor kartı `920×460` ve dinamik `.exe` boyutuyla düzeltildi.
- **Küçük ekran / yüksek DPI uyumu:** Pencere alt sınırı `1080×700` yerine `960×580` (`MinWidth`/`MinHeight`) olarak güncellendi ve `1366×768 @ %125` ekranlar için çalışma alanı sığdırması eklendi.

### Notlar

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
