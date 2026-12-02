# 🛡️ Güvenlik Politikası, Sıfır Telemetri Taahhüdü ve Kod İmzalama (Security & Code Signing Policy)

**PulseWin11**, sistem düzeyinde çalışan bir Windows aracı olduğu için **%100 şeffaflık ve doğrulanabilir güvenlik (Zero-Trust Verification)** ilkeleriyle geliştirilmiştir.

---

## 1. Sıfır Telemetri ve Ağ Gizliliği Garantisi (Zero-Telemetry Guarantee)

* **Veri Toplama Yoktur:** PulseWin11 hiçbir analitik, telemetri, cihaz kimliği veya kullanım istatistiği toplamaz; hiçbir uzak sunucuya veri göndermez.
* **Sıfır Üçüncü Taraf DLL / NuGet Paketi:** Tedarik zinciri (*supply-chain*) saldırı riskini sıfıra indirmek için dış paket kullanılmaz; yalnızca Microsoft Windows işletim sisteminin yerleşik `.NET` ve `Win32` sistem kütüphaneleriyle derlenir.
* **Yerel JSON Yedekleme:** Değiştirilen tüm Kayıt Defteri ve Servis ayarları yalnızca kendi bilgisayarınızda `%LOCALAPPDATA%\PulseWin11\Snapshots\` altında saklanır ve tek tıkla geri alınabilir.
* **Sistem Güvenliğine Dokunmaz:** Windows Defender, Güvenlik Duvarı (Firewall), UAC ve Windows Update çekirdek bileşenlerini devre dışı bırakan tehlikeli ayarlar bilinçli olarak hariç tutulmuştur.

---

## 2. Doğrulanabilir Derleme (Reproducible CI/CD & Build Provenance)

İndirdiğiniz `PulseWin11.exe` dosyasının kaynak kodla birebir aynı olduğunu iki yolla doğrulayabilirsiniz:

1. **GitHub Actions Provenance Doğrulaması:** Her sürüm Microsoft'un izole `windows-latest` bulut sunucularında [`.github/workflows/release.yml`](.github/workflows/release.yml) ile temiz kaynaktan derlenir ve kriptografik derleme kanıtı (*GitHub Artifact Attestation*) üretilir:
   ```powershell
   gh attestation verify PulseWin11.exe --owner huseyinyalciinn
   ```
2. **Kendi Bilgisayarınızda 2 Saniyede Derleme:** Hiçbir hazır `.exe` indirmeden kaynak kodu indirip Windows'un yerleşik `csc.exe` derleyicisiyle kendi `.exe` dosyanızı üretebilirsiniz:
   ```powershell
   powershell -ExecutionPolicy Bypass -File .\build.ps1
   ```

---

## 3. Kod İmzalama Politikası (Code Signing Policy — SignPath Foundation)

Ücretsiz kod imzalama altyapısı (**[SignPath.io](https://signpath.io)** / **SignPath Foundation**) kapsamında imzalanan sürümler için yetkilendirme rolleri:

* **Geliştirici & Onaylayıcı (Author / Reviewer / Approver):** [Hüseyin Yalçın (`@huseyinyalciinn`)](https://github.com/huseyinyalciinn)
* **Gizlilik Taahhüdü:** Bu program kullanıcı onayı olmadan kendi ağ iletişimi dışında hiçbir bilgiyi üçüncü taraflara aktarmaz.

---

## 4. Güvenlik Açığı Bildirimi (Reporting a Vulnerability)

Bir güvenlik bulgusu tespit ederseniz lütfen doğrudan geliştiriciye bildirin:
* **E-posta:** `huseyinyalciinn@gmail.com`
* **X (Twitter):** [@Huseyinyallcin](https://x.com/Huseyinyallcin)

Bildirimler 48 saat içinde incelenir ve doğrulanan bulgular için yama sürümü yayınlanır.
