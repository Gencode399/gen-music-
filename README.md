# GenMusic — YouTube Şarkı İndirici (WinUI 3)

Modern, hızlı ve kaliteli bir YouTube müzik/video indirici. **WinUI 3 + C# (.NET 8)** ile yazılmıştır; indirme motoru olarak **yt-dlp**, dönüştürme için **ffmpeg** kullanır.

## Özellikler

- **Panodan otomatik algılama:** YouTube bağlantısını kopyalayın, uygulama otomatik algılar ve yapıştırır.
- **Hızlı indirme:** Parçalı indirme (`--concurrent-fragments`), eşzamanlı kuyruk (1–8), otomatik yeniden deneme.
- **Format seçimi:**
  - Ses: MP3, M4A, FLAC, WAV, OGG, OPUS (MP3'te 128–320 kbps veya en iyi VBR)
  - Video: MP4, WEBM (En iyi / 1080p / 720p / 480p / 360p)
- **Çalma listesi desteği:** Tek tıkla tüm şarkıları indirin.
- **Video önizleme:** Küçük resim, başlık, kanal, süre, görüntülenme.
- **Küçük resim + metadata gömme:** MP3/M4A dosyalarına kapak ve etiket eklenir.
- **İndirme kuyruğu:** İlerleme, hız, tahmini süre, iptal, oynat, konum göster.
- **Tek dosya .exe:** Self-contained yayın; .NET kurulu olmasa da çalışır.
- **Otomatik araç yönetimi:** yt-dlp + ffmpeg ilk açılışta otomatik indirilir, tek tıkla güncellenir.

## Gereksinimler

- Windows 10 (1809+) veya Windows 11
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- Visual Studio 2022 17.8+ (WinUI 3 / Windows App SDK bileşenleriyle) — veya yalnızca .NET SDK + PowerShell

## GitHub Actions ile Derleme (önerilen)

Her push'ta GitHub Actions otomatik olarak `GenMusic.exe` üretir:

1. Repoda **Actions** sekmesine gidin → en son **Build GenMusic (.exe)** çalışmasını açın.
2. Sayfanın altındaki **Artifacts** bölümünden `GenMusic-win-x64` paketini indirin (zip içinde `GenMusic.exe` + `tools/`).
3. Zip'i çıkarıp `GenMusic.exe`'yi çalıştırın. İlk açılışta araçlar hazır değilse otomatik indirilir.

Etiketli sürümler (`v1.0.0` gibi) için **Releases** sayfasında zip paketi otomatik yayınlanır.

## Hızlı Başlangıç (yerel derleme)

PowerShell'de proje kökünde:

```powershell
.\scripts\build.ps1
```

Bu komut:

1. `tools/` klasörüne `yt-dlp.exe` ve `ffmpeg.exe` indirir,
2. Uygulamayı Release olarak derler,
3. Tek dosyalık `publish\GenMusic.exe` üretir (araçlar `publish\tools\` altında).

Çalıştırmak için `publish\GenMusic.exe` dosyasını açın. Araçlar eksikse uygulama ilk açılışta otomatik indirir.

## Manuel Derleme

```powershell
dotnet publish src\GenMusic.App\GenMusic.App.csproj -c Release -r win-x64 --self-contained true -o publish
```

## Kullanım

1. YouTube'da şarkının bağlantısını kopyalayın (Ctrl+C).
2. GenMusic otomatik algılar, bağlantıyı yapıştırır ve video bilgilerini getirir.
3. Tür (Ses/Video), format ve kaliteyi seçin.
4. **İndir**'e basın. Dosya varsayılan olarak `Müzik\GenMusic` klasörüne kaydedilir.

## Formatlar

| Tür   | Formatlar                  | Kalite seçenekleri                                        |
| ----- | -------------------------- | --------------------------------------------------------- |
| Ses   | MP3, M4A, FLAC, WAV, OGG, OPUS | MP3: En İyi (VBR), 320/256/192/128 kbps; diğerleri: en iyi |
| Video | MP4, WEBM                  | En İyi, 1080p, 720p, 480p, 360p                          |

## Nasıl Çalışır?

- **Arayüz:** WinUI 3 (Windows App SDK) + C# (.NET 8), Mica arka plan, MVVM benzeri yapı.
- **Motor:** yt-dlp (YouTube indirme) + ffmpeg (ses çıkarma, birleştirme, etiketleme).
- **Pano izleme:** `Clipboard.ContentChanged` olayı + yedek yoklama; YouTube URL regex ile tanınır.
- **İlerleme:** yt-dlp `--progress-template` çıktısı satır satır ayrıştırılır.
- **Ayarlar:** `%LocalAppData%\GenMusic\settings.json` içinde saklanır.

## Sorun Giderme

- **"Araçlar hazır değil":** Ayarlar bölümünden **Araçları Güncelle**'ye basın; internet bağlantısını kontrol edin.
- **Video bilgisi gelmiyor:** Bağlantının tam kopyalandığından emin olun (`youtube.com/watch` veya `youtu.be`). Bazı videolar (yaş sınırı, üyelik) indirilemez.
- **İndirme hata veriyor:** Genellikle geçici ağ/YouTube kısıtlamasıdır; tekrar deneyin veya araçları güncelleyin.
- **Antivirüs / SmartScreen uyarısı:** yt-dlp/ffmpeg imzasız exe'lerdir; ilk çalıştırmada Windows SmartScreen "Ek bilgi → Yine de çalıştır" isteyebilir.

## Proje Yapısı

```text
GenMusic.sln
src/GenMusic.App/          WinUI 3 uygulaması
  MainWindow.xaml(.cs)     Ana pencere
  ViewModels/              MainViewModel, ObservableObject
  Services/                YtDlpService, ClipboardService, DownloadManager, SettingsService
  Models/                  VideoInfo, DownloadItem, AppSettings, DownloadRequest
  Helpers/                 UrlHelper, FormatHelper, dönüştürücüler
scripts/
  download-tools.ps1       yt-dlp + ffmpeg indirir
  build.ps1                Derler + tek dosya .exe üretir
tools/                     Araçlar (git'e eklenmez, otomatik indirilir)
```

## Lisans

Bu proje eğitim amaçlıdır. YouTube içeriklerini yalnızca yasal haklarınız dahilinde indirin.
