# Güvenlik Politikası

PulseWin11 sistem ayarlarını değiştirebilen bir araçtır. Bu belge programın neye dokunup neye dokunmadığını, indirdiğiniz dosyayı nasıl doğrulayacağınızı ve bir güvenlik açığını nasıl bildireceğinizi anlatır.

## Veri ve ağ

- Program telemetri, kullanım istatistiği ya da cihaz kimliği toplamaz ve hiçbir sunucuya veri göndermez.
- Tek ağ isteği, kullanıcı "Güncelleme" düğmesine bastığında GitHub'ın sürüm API'sine yapılan sorgudur. Otomatik indirme yapılmaz; yeni sürüm varsa yalnızca sürüm sayfası açılır.
- DNS gecikme ölçümü, yalnızca kullanıcı başlattığında, listelenen DNS sunucularına ping gönderir.
- Üçüncü taraf kütüphane ya da paket kullanılmaz. Program yalnızca Windows ile gelen .NET Framework ve Win32 API'leriyle derlenir.

## Programın dokunmadıkları

Windows Defender, Güvenlik Duvarı, UAC ve Windows Update ayarlarını değiştiren kod yoktur. Defender'ın durumu yalnızca okunur ve kapalıysa kullanıcı uyarılır.

## Değişiklikler ve yedekler

- Kayıt defteri ve servis değişikliklerinden önce özgün değer `%LOCALAPPDATA%\PulseWin11\Snapshots` klasörüne yazılır. Yedek yazılamazsa değişiklik uygulanmaz.
- Dosya silen, uygulama kaldıran, servis durduran ve süreç sonlandıran işlemler, ne yapılacağını listeleyen bir onay penceresinden sonra çalışır. Komut satırı kipleri onay istemez.
- Otopilot varsayılan olarak kapalıdır.
- Güç planı, DNS, kaldırılan uygulamalar ve silinen dosyalar program içinden geri alınamaz.

## Sürümlerin doğrulanması

Her sürüm GitHub Actions üzerinde, bu depodaki [`release.yml`](.github/workflows/release.yml) iş akışıyla kaynak koddan derlenir. İş akışı dosyanın SHA-256 değerini ve bir derleme kanıtı (artifact attestation) üretir.

```powershell
# 1. SHA-256 değerini sürüm sayfasındaki SHA256SUMS.txt ile karşılaştırın
Get-FileHash .\PulseWin11.exe -Algorithm SHA256

# 2. Dosyanın bu depodaki iş akışı tarafından derlendiğini doğrulayın (GitHub CLI gerekir)
gh attestation verify .\PulseWin11.exe --owner huseyinyalciinn
```

Kaynak kodu kendiniz de derleyebilirsiniz:

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
```

Derleme bit düzeyinde tekrarlanabilir değildir: Windows'un yerleşik derleyicisi her derlemede farklı bir dosya üretir. Kendi derlediğiniz dosyanın SHA-256 değeri bu yüzden yayınlanan dosyayla aynı olmaz.

## Kod imzalama

Sürümler **henüz dijital olarak imzalanmıyor**. Bu nedenle Windows SmartScreen ilk çalıştırmada uyarı gösterir ve bazı küçük antivirüs motorları imzasız `.NET` dosyaları için sezgisel uyarı (`MSIL_Heur`) üretebilir. Örnek olarak `v2.4.0` [VirusTotal raporunda](https://www.virustotal.com/gui/file/da56bd406cc6179d0f7ebad68d240fe8e2d3dcca763c4bb3897a9293c234a135) 66/69 motor temizdir (Microsoft Defender, Kaspersky, Bitdefender, ESET, Malwarebytes ve CrowdStrike dahil). Açık kaynak projelere ücretsiz imzalama sağlayan [SignPath Foundation](https://signpath.org) üzerinden imzalama planlanıyor. İmzalama başladığında bu bölüm, imzalayan sertifikanın bilgileriyle güncellenecek.

## Bilinen sınırlamalar

- Yedek dosyaları kullanıcının kendi profil klasöründe durur ve o kullanıcı adına çalışan her program tarafından değiştirilebilir. Program yönetici olarak çalışırken bu dosyalardan okuduğu servis adlarını ve karantina kayıtlarını kullanmadan önce doğrular; yine de yedeklerin yalnızca yöneticilerin yazabildiği bir konuma taşınması planlanıyor.
- Disk temizliği klasör bağlantılarına girmez. Denetim ile silme arasında kuramsal bir yarış penceresi vardır.
- İmza doğrulaması iptal listelerini (revocation) denetlemez.

## Güvenlik açığı bildirme

Bir açık bulduysanız lütfen herkese açık bir issue açmayın.

- GitHub'da bu deponun **Security** sekmesinde "Report a vulnerability" bağlantısı görünüyorsa onu kullanın, ya da
- `huseyinyalciinn@gmail.com` adresine yazın.

Bildiriminizde etkilenen sürümü, adımları ve mümkünse bir örnek ekleyin. Doğrulanan açıklar için düzeltme yayınlanır ve [CHANGELOG.md](CHANGELOG.md) dosyasında belirtilir.
