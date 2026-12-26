# Güvenlik Politikası

PulseWin11 sistem ayarlarını değiştirebilen bir araçtır. Bu belge programın neye dokunup neye dokunmadığını, indirdiğiniz dosyayı nasıl doğrulayacağınızı ve bir güvenlik açığını nasıl bildireceğinizi anlatır.

## Veri ve ağ

- Program telemetri, kullanım istatistiği ya da cihaz kimliği toplamaz ve arka planda hiçbir sunucuya veri göndermez.
- Ağ istekleri yalnızca kullanıcı açıkça başlattığında yapılır: (1) "Güncelleme" düğmesine basıldığında GitHub sürüm API'sine sorgu, (2) DNS gecikme ölçümü başlatıldığında listelenen DNS sunucularına ping, (3) kullanıcı "💬 Geri Bildirim" penceresini açıp mesaj yazarak "Gönder"e bastığında geri bildirim mesajının iletilmesi.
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

Sürümler **henüz dijital olarak imzalanmıyor**. Bu nedenle Windows SmartScreen ilk çalıştırmada uyarı gösterir ve bazı küçük antivirüs motorları imzasız `.NET` dosyaları için sezgisel uyarı (`MSIL_Heur` / `Wacatac.B!ml`) üretebilir. Güncel `v2.4.2` [VirusTotal raporunda](https://www.virustotal.com/gui/file/6feb22fbc5ee07112ab010d3bf89e1839df98ea6cbca7e441936ca86b94fb432) 66/67 motor temizdir (Microsoft Defender dahil); önceki `v2.4.0` [VirusTotal raporunda](https://www.virustotal.com/gui/file/da56bd406cc6179d0f7ebad68d240fe8e2d3dcca763c4bb3897a9293c234a135) ve `v2.4.1` [VirusTotal raporunda](https://www.virustotal.com/gui/file/e24056ecb06a9f50f82fb562962366063eea0306a49fde2737c527c08c70b141) 66/69 motor temizdir (Microsoft Defender, Kaspersky, Bitdefender, ESET, Malwarebytes ve CrowdStrike dahil). Açık kaynak projelere ücretsiz imzalama sağlayan [SignPath Foundation](https://signpath.org) üzerinden imzalama planlanıyor. İmzalama başladığında bu bölüm, imzalayan sertifikanın bilgileriyle güncellenecek.

### Code Signing Policy (SignPath Foundation)

PulseWin11 is a 100% free, MIT-licensed open-source project. Once accepted into the [SignPath Foundation](https://signpath.org) program, free code signing will be provided by [SignPath.io](https://signpath.io), using a certificate issued by the SignPath Foundation.

- **Team Roles & Responsibilities (Roller ve Sorumluluklar):**
  - **Committers / Authors (Yazarlar):** Repository maintainers (`Hüseyin Yalçın` — `@huseyinyalciinn`) and external open-source contributors submitting changes via pull requests. Direct pushes to the protected `main` branch are disabled.
  - **Reviewers (İnceleyiciler):** `Hüseyin Yalçın` (`@huseyinyalciinn`) reviews every pull request alongside mandatory Windows CI compilation and regression checks ([`build.yml`](.github/workflows/build.yml)).
  - **Approvers (Onaylayıcılar):** `Hüseyin Yalçın` (`@huseyinyalciinn`, protected with two-factor authentication / 2FA) reviews and explicitly approves signing requests only for tagged release builds compiled directly from source via [`release.yml`](.github/workflows/release.yml) on GitHub Actions.
- **Privacy Policy (Gizlilik Politikası):**
  - This program will not transfer any information to other networked systems unless specifically requested by the user or the person installing or operating it.
  - Specifically: PulseWin11 collects zero telemetry, analytics, usage metrics, or crash dumps. The only network operations are (1) querying the GitHub Releases API when the user explicitly clicks the Update check button, (2) sending ICMP ping packets to the listed public DNS resolvers when the user explicitly runs the DNS latency benchmark, and (3) sending a user-written feedback note only when the user explicitly opens the Feedback dialog and clicks Send.

## Bilinen sınırlamalar

- Yedek dosyaları kullanıcının kendi profil klasöründe durur ve o kullanıcı adına çalışan her program tarafından değiştirilebilir. Program yönetici olarak çalışırken bu dosyalardan okuduğu servis adlarını ve karantina kayıtlarını kullanmadan önce doğrular; yine de yedeklerin yalnızca yöneticilerin yazabildiği bir konuma taşınması planlanıyor.
- Disk temizliği klasör bağlantılarına girmez. Denetim ile silme arasında kuramsal bir yarış penceresi vardır.
- İmza doğrulaması iptal listelerini (revocation) denetlemez.

## Güvenlik açığı bildirme

Bir açık bulduysanız lütfen herkese açık bir issue açmayın.

- GitHub'da bu deponun **Security** sekmesinde "Report a vulnerability" bağlantısı görünüyorsa onu kullanın, ya da
- `huseyinyalciinn@gmail.com` adresine yazın.

Bildiriminizde etkilenen sürümü, adımları ve mümkünse bir örnek ekleyin. Doğrulanan açıklar için düzeltme yayınlanır ve [CHANGELOG.md](CHANGELOG.md) dosyasında belirtilir.
