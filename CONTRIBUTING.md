# Katkı Rehberi

Katkılarınız memnuniyetle karşılanır: hata bildirimi, çeviri, belge düzeltmesi ya da kod.

## Hata bildirme

Bir [issue](https://github.com/huseyinyalciinn/pulsewin11/issues) açın ve şunları ekleyin:

- Program sürümü (`PulseWin11.exe --version`) ve Windows sürümü
- Ne yaptığınız, ne beklediğiniz, ne olduğu
- Varsa günlük dosyası: `%LOCALAPPDATA%\PulseWin11\pulsewin11.log`

Güvenlik açıklarını issue olarak değil, [SECURITY.md](SECURITY.md) dosyasındaki yolla bildirin.

## Derleme

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
```

Betik, Windows ile gelen .NET Framework derleyicisini (`csc.exe`) kullanır; başka bir araç kurmanız gerekmez.

**Derleyici C# 5 ile sınırlıdır.** Şunlar derlenmez: `$"..."` dizgileri, `?.` işleci, `nameof`, `=>` ile üye tanımı, `out var`, otomatik özellik başlatıcıları, desen eşleştirme ve tuple'lar. Yeni bağımlılık ya da NuGet paketi eklenmez.

## Değişiklik gönderme

1. `main` dalından bir dal açın.
2. Değişikliği küçük ve tek amaçlı tutun. İlgisiz yeniden biçimlendirme yapmayın.
3. Kullanıcıya görünen her metni `Loc.T("Türkçe", "English")` ile iki dilde yazın.
4. Kullanıcıyı etkileyen değişiklikleri [CHANGELOG.md](CHANGELOG.md) dosyasına ekleyin.
5. Pull request açın. Açıklamada ne değiştiğini, nedenini ve nasıl denediğinizi yazın.

Her pull request GitHub Actions üzerinde derlenir ve derlenen program bir Windows makinesinde çalıştırılır: `--version`, `--self-audit`, ana pencerenin sekmeleri, tepsi kipi ve tek kopya denetimi, ardından disk temizliğinin bir klasör bağlantısını izlemediğini doğrulayan test. Bu denetimler geçmeden birleştirme yapılmaz.

## Güvenlik kuralları

Program yönetici yetkisiyle çalışabildiği için aşağıdaki kurallar her değişiklik için geçerlidir:

- **Önce yedek, sonra değişiklik.** Geri alınabilir bir ayar, özgün değeri kaydedilmeden değiştirilmez.
- **Önce onay.** Dosya silen, uygulama kaldıran, servis durduran ya da süreç sonlandıran her arayüz işlemi, ne yapacağını listeleyen bir onay penceresi gösterir. Hiçbir öğe ön seçili gelmez.
- **Sonucu doğrula.** Bir işlem, durumu yeniden okunmadan "başarılı" olarak gösterilmez.
- **Diskten okunan veriye güvenme.** JSON dosyalarından gelen adlar ve yollar, bir komuta ya da dosya işlemine verilmeden önce doğrulanır.
- **Araçları tam yolla çağır.** Sistem araçları `CommandRunner` üzerinden başlatılır.
- **Klasör bağlantılarına girme.** Dosya silen kod, `ReparsePoint` özniteliği taşıyan dizinleri atlar.
- **Windows güvenliğine dokunma.** Defender, Güvenlik Duvarı, UAC ve Windows Update ayarlarını değiştiren kod kabul edilmez.

Yıkıcı işlevleri (`--clean-disk`, `--auto-heal`, uygulama kaldırma) kendi bilgisayarınızda değil, bir sanal makinede deneyin.

## Çeviri

Arayüz metinleri `src/LocalizationAndBackup.cs` içindedir. Sekiz dile çevrilen anahtarlar `BuildPhraseTable` içinde, yalnızca Türkçe ve İngilizce olan metinler `Loc.T(...)` çağrılarındadır. Eksik bir çeviriyi tamamlamak iyi bir ilk katkıdır.

## Lisans

Gönderdiğiniz katkılar projenin [MIT lisansı](LICENSE) altında yayınlanır.
