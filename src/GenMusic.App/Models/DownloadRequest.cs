namespace GenMusic.App.Models;

public sealed class DownloadRequest
{
    public string Url { get; set; } = "";
    public string OutputFolder { get; set; } = "";
    public string Mode { get; set; } = "Audio"; // Audio | Video
    public string AudioFormat { get; set; } = "mp3";
    public string AudioQuality { get; set; } = "best"; // best | 320 | 256 | 192 | 128
    public string VideoFormat { get; set; } = "mp4";
    public string Resolution { get; set; } = "1080"; // best | 1080 | 720 | 480 | 360
    public bool IncludePlaylist { get; set; }
    public bool EmbedThumbnail { get; set; } = true;
    public bool EmbedMetadata { get; set; } = true;
}

public sealed class DownloadProgress
{
    public double Percent { get; set; }
    public string Speed { get; set; } = "";
    public string Eta { get; set; } = "";
    public long DownloadedBytes { get; set; }
    public long? TotalBytes { get; set; }
    public string Status { get; set; } = "";
}

public sealed class DownloadResult
{
    public bool Success { get; set; }
    public string? FilePath { get; set; }
    public string? Error { get; set; }
}
