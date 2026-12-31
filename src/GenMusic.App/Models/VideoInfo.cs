using GenMusic.App.Helpers;

namespace GenMusic.App.Models;

public sealed class VideoInfo
{
    public string Id { get; set; } = "";
    public string Title { get; set; } = "";
    public string Uploader { get; set; } = "";
    public string Channel { get; set; } = "";
    public long DurationSeconds { get; set; }
    public long ViewCount { get; set; }
    public string Thumbnail { get; set; } = "";
    public string WebpageUrl { get; set; } = "";
    public int FormatCount { get; set; }
    public bool IsLive { get; set; }

    public string DurationText => FormatHelper.FormatDuration(DurationSeconds);
    public string ViewCountText => FormatHelper.FormatViews(ViewCount);
}
