namespace GenMusic.App.Models;

public sealed class AppSettings
{
    public string DownloadFolder { get; set; } = "";
    public int MaxConcurrency { get; set; } = 3;
    public bool AutoPaste { get; set; } = true;
    public bool AutoFetch { get; set; } = true;
    public bool EmbedMetadata { get; set; } = true;
    public bool EmbedThumbnail { get; set; } = true;
    public string LastMode { get; set; } = "Ses";
    public string LastAudioFormat { get; set; } = "MP3";
    public string LastAudioQuality { get; set; } = "En İyi (VBR)";
    public string LastVideoFormat { get; set; } = "MP4";
    public string LastResolution { get; set; } = "1080p";
}
