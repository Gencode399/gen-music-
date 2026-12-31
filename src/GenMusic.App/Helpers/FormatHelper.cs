namespace GenMusic.App.Helpers;

public static class FormatHelper
{
    public static string FormatDuration(long seconds)
    {
        if (seconds <= 0)
            return "—";
        var time = TimeSpan.FromSeconds(seconds);
        return time.TotalHours >= 1
            ? $"{(int)time.TotalHours}:{time.Minutes:D2}:{time.Seconds:D2}"
            : $"{time.Minutes}:{time.Seconds:D2}";
    }

    public static string FormatViews(long views)
    {
        if (views >= 1_000_000)
            return $"{views / 1_000_000.0:0.0} Mn";
        if (views >= 1_000)
            return $"{views / 1_000.0:0.0} B";
        return views.ToString();
    }
}
