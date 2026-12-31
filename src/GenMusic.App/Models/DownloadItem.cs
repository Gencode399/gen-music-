using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace GenMusic.App.Models;

public enum DownloadStatus
{
    Queued,
    Downloading,
    Completed,
    Failed,
    Cancelled
}

public sealed class DownloadItem : INotifyPropertyChanged
{
    private DownloadStatus _status = DownloadStatus.Queued;
    private double _progress;
    private string _speed = "";
    private string _eta = "";
    private string? _filePath;
    private string? _error;

    public Guid Id { get; } = Guid.NewGuid();
    public string Url { get; set; } = "";
    public string Title { get; set; } = "";
    public string FormatLabel { get; set; } = "";
    public DateTime AddedAt { get; set; } = DateTime.Now;
    public DateTime? CompletedAt { get; set; }

    public DownloadStatus Status
    {
        get => _status;
        set
        {
            if (SetProperty(ref _status, value))
            {
                OnPropertyChanged(nameof(StatusText));
                OnPropertyChanged(nameof(DetailText));
            }
        }
    }

    public double Progress
    {
        get => _progress;
        set => SetProperty(ref _progress, value);
    }

    public string Speed
    {
        get => _speed;
        set
        {
            if (SetProperty(ref _speed, value))
                OnPropertyChanged(nameof(DetailText));
        }
    }

    public string Eta
    {
        get => _eta;
        set
        {
            if (SetProperty(ref _eta, value))
                OnPropertyChanged(nameof(DetailText));
        }
    }

    public string? FilePath
    {
        get => _filePath;
        set
        {
            if (SetProperty(ref _filePath, value))
                OnPropertyChanged(nameof(DetailText));
        }
    }

    public string? Error
    {
        get => _error;
        set
        {
            if (SetProperty(ref _error, value))
                OnPropertyChanged(nameof(DetailText));
        }
    }

    public string StatusText => Status switch
    {
        DownloadStatus.Queued => "Sırada bekliyor",
        DownloadStatus.Downloading => "İndiriliyor",
        DownloadStatus.Completed => "Tamamlandı ✓",
        DownloadStatus.Failed => "Hata",
        DownloadStatus.Cancelled => "İptal edildi",
        _ => ""
    };

    public string DetailText => Status switch
    {
        DownloadStatus.Downloading => $"{Speed} • ETA {Eta}".Trim(),
        DownloadStatus.Completed => FilePath ?? "",
        DownloadStatus.Failed => Error ?? "Bilinmeyen hata",
        DownloadStatus.Cancelled => Error ?? "",
        _ => $"{FormatLabel} • {AddedAt:HH:mm}"
    };

    public event PropertyChangedEventHandler? PropertyChanged;

    private bool SetProperty<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
            return false;
        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        return true;
    }

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}
