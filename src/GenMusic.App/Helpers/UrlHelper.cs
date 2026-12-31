using System.Text.RegularExpressions;

namespace GenMusic.App.Helpers;

public static partial class UrlHelper
{
    [GeneratedRegex(@"https?://(?:www\.|m\.|music\.)?(?:youtube\.com/(?:watch|shorts|live|playlist|embed|v)|youtu\.be/)[^\s""'<>]+", RegexOptions.IgnoreCase)]
    private static partial Regex YouTubeRegex();

    public static bool IsYouTubeUrl(string? text)
        => !string.IsNullOrWhiteSpace(text) && YouTubeRegex().IsMatch(text.Trim());

    public static string? ExtractYouTubeUrl(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return null;
        var match = YouTubeRegex().Match(text.Trim());
        return match.Success ? match.Value.TrimEnd('.', ',', ')', ']', ';') : null;
    }
}
