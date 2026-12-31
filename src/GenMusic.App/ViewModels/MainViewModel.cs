using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Diagnostics;
using Microsoft.UI.Dispatching;
using Windows.ApplicationModel.DataTransfer;
using GenMusic.App.Helpers;
using GenMusic.App.Models;
using GenMusic.App.Services;

namespace GenMusic.App.ViewModels;

public sealed class MainViewModel : ObservableObject
{
    private readonly YtDlpService _ytDlp = new();
    private readonly SettingsService _settingsService = new();
    private readonly DownloadManager _downloads;
    private readonly AppSettings _settings;
    private readonly ClipboardService _clipboard;
    private CancellationTokenSource? _fetchCts;

    private string _url = "";
    private string _statusMessage = "Bağlantıyı kopyalayın — otomatik algılanır.";
    private string _toolsStatus = "Araçlar kontrol ediliyor…";
    private string _ytDlpVersion = "";
    private bool _isFetching;
    private VideoInfo? _videoInfo;
    private string _selectedMode = "Ses";
    private string _selectedAudioFormat = "MP3";
    private string _selectedAudioQuality = "En İyi (VBR)";
    private string _selectedVideoFormat = "MP4";
    private string _selectedResolution = "1080p";
    private bool _includePlaylist;
    private bool _embedMetadata = true;
    private bool _embedThumbnail = true;
    private string _downloadFolder = "";
    private bool _autoPaste = true;
    private bool _autoFetch = true;
    private double _maxConcurrency = 3;

    public MainViewModel()
    {
        _settings = _settingsService.Load();
        _downloads = new DownloadManager(_ytDlp, DispatcherQueue.GetForCurrentThread()!);
        _downloads.MaxConcurrency = _settings.MaxConcurrency;
        _downloads.Items.CollectionChanged += OnQueueChanged;

        _downloadFolder = string.IsNullOrWhiteSpace(_settings.DownloadFolder)
            ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyMusic), "GenMusic")
            : _settings.DownloadFolder;
        _autoPaste = _settings.AutoPaste;
        _autoFetch = _settings.AutoFetch;
        _embedMetadata = _settings.EmbedMetadata;
        _embedThumbnail = _settings.EmbedThumbnail;
        _selectedMode = _settings.LastMode;
        _selectedAudioFormat = _settings.LastAudioFormat;
        _selectedAudioQuality = _settings.LastAudioQuality;
        _selectedVideoFormat = _settings.LastVideoFormat;
        _selectedResolution = _settings.LastResolution;
        _maxConcurrency = _settings.MaxConcurrency;

        _clipboard = new ClipboardService(DispatcherQueue.GetForCurrentThread()!);
        _clipboard.AutoPasteEnabled = _autoPaste;
        _clipboard.YouTubeUrlDetected += OnYouTubeUrlDetected;

        _ = InitializeAsync();
    }

    public ObservableCollection<DownloadItem> Queue => _downloads.Items;

    public string[] Modes { get; } = { "Ses", "Video" };
    public string[] AudioFormatLabels { get; } = { "MP3", "M4A", "FLAC", "WAV", "OGG", "OPUS" };
    public string[] AudioQualityLabels { get; } = { "En İyi (VBR)", "320 kbps", "256 kbps", "192 kbps", "128 kbps" };
    public string[] VideoFormatLabels { get; } = { "MP4", "WEBM" };
    public string[] ResolutionLabels { get; } = { "En İyi", "1080p", "720p", "480p", "360p" };

    public string Url
    {
        get => _url;
        set => SetProperty(ref _url, value);
    }

    public string StatusMessage
    {
        get => _statusMessage;
        set => SetProperty(ref _statusMessage, value);
    }

    public string ToolsStatus
    {
        get => _toolsStatus;
        set => SetProperty(ref _toolsStatus, value);
    }

    public string YtDlpVersion
    {
        get => _ytDlpVersion;
        set => SetProperty(ref _ytDlpVersion, value);
    }

    public bool IsFetching
    {
        get => _isFetching;
        set => SetProperty(ref _isFetching, value);
    }

    public VideoInfo? VideoInfo
    {
        get => _videoInfo;
        set
        {
            if (SetProperty(ref _videoInfo, value))
            {
                OnPropertyChanged(nameof(HasVideoInfo));
                OnPropertyChanged(nameof(VideoTitle));
                OnPropertyChanged(nameof(VideoMeta));
            }
        }
    }

    public bool HasVideoInfo => VideoInfo != null;

    public string VideoTitle => VideoInfo?.Title ?? "";

    public string VideoMeta => VideoInfo == null
        ? ""
        : $"{VideoInfo.Uploader} • {VideoInfo.DurationText} • {VideoInfo.ViewCountText} görüntülenme • {VideoInfo.FormatCount} format";

    public string SelectedMode
    {
        get => _selectedMode;
        set
        {
            if (SetProperty(ref _selectedMode, value))
            {
                OnPropertyChanged(nameof(IsAudioMode));
                OnPropertyChanged(nameof(IsVideoMode));
                SaveSettings();
            }
        }
    }

    public bool IsAudioMode => SelectedMode == "Ses";
    public bool IsVideoMode => SelectedMode == "Video";

    public string SelectedAudioFormat
    {
        get => _selectedAudioFormat;
        set
        {
            if (SetProperty(ref _selectedAudioFormat, value))
                SaveSettings();
        }
    }

    public string SelectedAudioQuality
    {
        get => _selectedAudioQuality;
        set
        {
            if (SetProperty(ref _selectedAudioQuality, value))
                SaveSettings();
        }
    }

    public string SelectedVideoFormat
    {
        get => _selectedVideoFormat;
        set
        {
            if (SetProperty(ref _selectedVideoFormat, value))
                SaveSettings();
        }
    }

    public string SelectedResolution
    {
        get => _selectedResolution;
        set
        {
            if (SetProperty(ref _selectedResolution, value))
                SaveSettings();
        }
    }

    public bool IncludePlaylist
    {
        get => _includePlaylist;
        set => SetProperty(ref _includePlaylist, value);
    }

    public bool EmbedMetadata
    {
        get => _embedMetadata;
        set
        {
            if (SetProperty(ref _embedMetadata, value))
                SaveSettings();
        }
    }

    public bool EmbedThumbnail
    {
        get => _embedThumbnail;
        set
        {
            if (SetProperty(ref _embedThumbnail, value))
                SaveSettings();
        }
    }

    public string DownloadFolder
    {
        get => _downloadFolder;
        set
        {
            if (SetProperty(ref _downloadFolder, value))
                SaveSettings();
        }
    }

    public bool AutoPaste
    {
        get => _autoPaste;
        set
        {
            if (SetProperty(ref _autoPaste, value))
            {
                _clipboard.AutoPasteEnabled = value;
                SaveSettings();
            }
        }
    }

    public bool AutoFetch
    {
        get => _autoFetch;
        set
        {
            if (SetProperty(ref _autoFetch, value))
                SaveSettings();
        }
    }

    public double MaxConcurrency
    {
        get => _maxConcurrency;
        set
        {
            if (SetProperty(ref _maxConcurrency, value))
            {
                _downloads.MaxConcurrency = Math.Max(1, (int)value);
                OnPropertyChanged(nameof(MaxConcurrencyText));
                SaveSettings();
            }
        }
    }

    public string MaxConcurrencyText => $"{(int)MaxConcurrency} eşzamanlı indirme";

    public bool HasNoQueue => Queue.Count == 0;

    public event Action<VideoInfo>? VideoInfoLoaded;
    public event Action<string>? DetectedUrl;

    private void OnQueueChanged(object? sender, NotifyCollectionChangedEventArgs e)
        => OnPropertyChanged(nameof(HasNoQueue));

    private void OnYouTubeUrlDetected(string url)
    {
        if (string.Equals(Url, url, StringComparison.OrdinalIgnoreCase))
            return;
        Url = url;
        StatusMessage = "YouTube bağlantısı algılandı ve yapıştırıldı ✓";
        DetectedUrl?.Invoke(url);
        if (AutoFetch)
            _ = FetchInfoAsync();
    }

    private async Task InitializeAsync()
    {
        try
        {
            if (!_ytDlp.ToolsReady)
            {
                ToolsStatus = "Araçlar indiriliyor (yt-dlp + ffmpeg)…";
                var progress = new Progress<string>(s => ToolsStatus = s);
                await _ytDlp.EnsureToolsAsync(progress);
            }
            var version = await _ytDlp.GetVersionAsync();
            YtDlpVersion = string.IsNullOrWhiteSpace(version) ? "" : $"yt-dlp {version}";
            ToolsStatus = "Hazır ✓";
            StatusMessage = "Hazır. YouTube bağlantısını kopyalayın.";
        }
        catch (Exception ex)
        {
            ToolsStatus = "Araçlar hazır değil — 'Araçları Güncelle' ile tekrar deneyin.";
            StatusMessage = $"Araç hatası: {ex.Message}";
        }
    }

    public async Task FetchInfoAsync()
    {
        var url = UrlHelper.ExtractYouTubeUrl(Url);
        if (url == null)
        {
            StatusMessage = "Geçerli bir YouTube bağlantısı girin.";
            return;
        }
        Url = url;
        _fetchCts?.Cancel();
        _fetchCts?.Dispose();
        _fetchCts = new CancellationTokenSource();
        IsFetching = true;
        StatusMessage = "Video bilgileri alınıyor…";
        try
        {
            var info = await _ytDlp.GetInfoAsync(url, _fetchCts.Token);
            if (info == null)
            {
                StatusMessage = "Bilgiler alınamadı. Bağlantıyı ve interneti kontrol edin.";
                return;
            }
            VideoInfo = info;
            StatusMessage = "Bilgiler hazır. Formatı seçip İndir'e basın.";
            VideoInfoLoaded?.Invoke(info);
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception ex)
        {
            StatusMessage = $"Hata: {ex.Message}";
        }
        finally
        {
            IsFetching = false;
        }
    }

    public async Task PasteFromClipboardAsync()
    {
        try
        {
            var content = Clipboard.GetContent();
            if (!content.Contains(StandardDataFormats.Text))
            {
                StatusMessage = "Panoda metin yok.";
                return;
            }
            var text = await content.GetTextAsync();
            var url = UrlHelper.ExtractYouTubeUrl(text);
            if (url == null)
            {
                StatusMessage = "Panodaki metin YouTube bağlantısı değil.";
                return;
            }
            Url = url;
            StatusMessage = "Bağlantı yapıştırıldı ✓";
            if (AutoFetch)
                _ = FetchInfoAsync();
        }
        catch (Exception ex)
        {
            StatusMessage = $"Yapıştırma hatası: {ex.Message}";
        }
    }

    public void StartDownload()
    {
        var url = UrlHelper.ExtractYouTubeUrl(Url);
        if (url == null)
        {
            StatusMessage = "Önce geçerli bir YouTube bağlantısı girin.";
            return;
        }
        if (string.IsNullOrWhiteSpace(DownloadFolder))
        {
            StatusMessage = "İndirme klasörü seçin.";
            return;
        }
        try
        {
            Directory.CreateDirectory(DownloadFolder);
        }
        catch (Exception ex)
        {
            StatusMessage = $"Klasör oluşturulamadı: {ex.Message}";
            return;
        }

        var isAudio = SelectedMode == "Ses";
        var request = new DownloadRequest
        {
            Url = url,
            OutputFolder = DownloadFolder,
            Mode = isAudio ? "Audio" : "Video",
            AudioFormat = MapAudioFormat(SelectedAudioFormat),
            AudioQuality = MapAudioQuality(SelectedAudioQuality),
            VideoFormat = SelectedVideoFormat.ToLowerInvariant(),
            Resolution = MapResolution(SelectedResolution),
            IncludePlaylist = IncludePlaylist,
            EmbedThumbnail = EmbedThumbnail,
            EmbedMetadata = EmbedMetadata
        };

        var item = new DownloadItem
        {
            Url = url,
            Title = VideoInfo?.Title ?? url,
            FormatLabel = isAudio
                ? $"{SelectedAudioFormat} • {SelectedAudioQuality}"
                : $"{SelectedVideoFormat} • {SelectedResolution}"
        };

        _downloads.Enqueue(item, request);
        StatusMessage = "İndirme kuyruğa eklendi.";
        SaveSettings();
    }

    public void CancelItem(Guid id) => _downloads.Cancel(id);

    public void ClearFinished() => _downloads.ClearFinished();

    public void PlayItem(DownloadItem item)
    {
        if (string.IsNullOrWhiteSpace(item.FilePath) || !File.Exists(item.FilePath))
            return;
        Process.Start(new ProcessStartInfo(item.FilePath) { UseShellExecute = true });
    }

    public void RevealItem(DownloadItem item)
    {
        if (string.IsNullOrWhiteSpace(item.FilePath) || !File.Exists(item.FilePath))
            return;
        Process.Start(new ProcessStartInfo("explorer.exe", $"/select,\"{item.FilePath}\"") { UseShellExecute = true });
    }

    public void OpenDownloadFolder()
    {
        if (string.IsNullOrWhiteSpace(DownloadFolder))
            return;
        try
        {
            Directory.CreateDirectory(DownloadFolder);
            Process.Start(new ProcessStartInfo(DownloadFolder) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            StatusMessage = $"Klasör açılamadı: {ex.Message}";
        }
    }

    public async Task UpdateToolsAsync()
    {
        ToolsStatus = "Araçlar güncelleniyor…";
        try
        {
            foreach (var folder in new[] { _ytDlp.LocalToolsFolder, _ytDlp.ToolsFolder })
            {
                try
                {
                    File.Delete(Path.Combine(folder, "yt-dlp.exe"));
                }
                catch
                {
                }
                try
                {
                    File.Delete(Path.Combine(folder, "ffmpeg.exe"));
                }
                catch
                {
                }
            }
            var progress = new Progress<string>(s => ToolsStatus = s);
            await _ytDlp.EnsureToolsAsync(progress);
            var version = await _ytDlp.GetVersionAsync();
            YtDlpVersion = string.IsNullOrWhiteSpace(version) ? "" : $"yt-dlp {version}";
            ToolsStatus = "Hazır ✓";
            StatusMessage = "Araçlar güncellendi.";
        }
        catch (Exception ex)
        {
            ToolsStatus = "Araçlar hazır değil.";
            StatusMessage = $"Güncelleme hatası: {ex.Message}";
        }
    }

    private void SaveSettings()
    {
        _settings.DownloadFolder = DownloadFolder;
        _settings.AutoPaste = AutoPaste;
        _settings.AutoFetch = AutoFetch;
        _settings.EmbedMetadata = EmbedMetadata;
        _settings.EmbedThumbnail = EmbedThumbnail;
        _settings.MaxConcurrency = (int)MaxConcurrency;
        _settings.LastMode = SelectedMode;
        _settings.LastAudioFormat = SelectedAudioFormat;
        _settings.LastAudioQuality = SelectedAudioQuality;
        _settings.LastVideoFormat = SelectedVideoFormat;
        _settings.LastResolution = SelectedResolution;
        _settingsService.Save(_settings);
    }

    private static string MapAudioFormat(string label) => label.Trim().ToLowerInvariant() switch
    {
        "ogg" => "vorbis",
        var other => other
    };

    private static string MapAudioQuality(string label) => label switch
    {
        "En İyi (VBR)" => "best",
        "320 kbps" => "320",
        "256 kbps" => "256",
        "192 kbps" => "192",
        "128 kbps" => "128",
        _ => "best"
    };

    private static string MapResolution(string label) => label switch
    {
        "En İyi" => "best",
        "1080p" => "1080",
        "720p" => "720",
        "480p" => "480",
        "360p" => "360",
        _ => "best"
    };
}
