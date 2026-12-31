using System.Diagnostics;
using System.Globalization;
using System.IO.Compression;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using GenMusic.App.Models;

namespace GenMusic.App.Services;

public sealed partial class YtDlpService
{
    private const string YtDlpDownloadUrl = "https://github.com/yt-dlp/yt-dlp/releases/latest/download/yt-dlp.exe";
    private const string FfmpegDownloadUrl = "https://www.gyan.dev/ffmpeg/builds/ffmpeg-release-essentials.zip";

    public string ToolsFolder => Path.Combine(AppContext.BaseDirectory, "tools");

    public string LocalToolsFolder => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GenMusic", "tools");

    public string? FindYtDlp()
    {
        foreach (var dir in new[] { ToolsFolder, AppContext.BaseDirectory, LocalToolsFolder })
        {
            var path = Path.Combine(dir, "yt-dlp.exe");
            if (File.Exists(path))
                return path;
        }
        return null;
    }

    public string? FindFfmpeg()
    {
        foreach (var dir in new[] { ToolsFolder, AppContext.BaseDirectory, LocalToolsFolder })
        {
            var path = Path.Combine(dir, "ffmpeg.exe");
            if (File.Exists(path))
                return path;
        }
        return null;
    }

    public bool ToolsReady => FindYtDlp() != null && FindFfmpeg() != null;

    public async Task EnsureToolsAsync(IProgress<string>? progress, CancellationToken ct = default)
    {
        Directory.CreateDirectory(LocalToolsFolder);

        if (FindYtDlp() == null)
        {
            progress?.Report("yt-dlp indiriliyor…");
            await DownloadFileAsync(YtDlpDownloadUrl, Path.Combine(LocalToolsFolder, "yt-dlp.exe"), ct);
        }

        if (FindFfmpeg() == null)
        {
            progress?.Report("ffmpeg indiriliyor…");
            var zipPath = Path.Combine(LocalToolsFolder, "ffmpeg.zip");
            await DownloadFileAsync(FfmpegDownloadUrl, zipPath, ct);
            using (var archive = ZipFile.OpenRead(zipPath))
            {
                foreach (var entry in archive.Entries)
                {
                    if (entry.FullName.EndsWith("bin/ffmpeg.exe", StringComparison.OrdinalIgnoreCase) ||
                        entry.FullName.EndsWith("bin\\ffmpeg.exe", StringComparison.OrdinalIgnoreCase))
                    {
                        entry.ExtractToFile(Path.Combine(LocalToolsFolder, "ffmpeg.exe"), overwrite: true);
                        break;
                    }
                }
            }
            File.Delete(zipPath);
        }
    }

    public async Task<string> GetVersionAsync(CancellationToken ct = default)
    {
        var ytdlp = FindYtDlp();
        if (ytdlp == null)
            return "";
        try
        {
            var (exit, stdout, _) = await RunProcessAsync(ytdlp, new List<string> { "--version" }, ct);
            return exit == 0 ? stdout.Trim() : "";
        }
        catch
        {
            return "";
        }
    }

    public async Task<VideoInfo?> GetInfoAsync(string url, CancellationToken ct = default)
    {
        var ytdlp = FindYtDlp() ?? throw new InvalidOperationException("yt-dlp bulunamadı. 'Araçları Güncelle' ile indirin.");
        var args = new List<string> { "--dump-single-json", "--no-playlist", "--skip-download", "--no-warnings", url };
        var (exit, stdout, _) = await RunProcessAsync(ytdlp, args, ct);
        if (exit != 0 || string.IsNullOrWhiteSpace(stdout))
            return null;

        var jsonStart = stdout.IndexOf('{');
        if (jsonStart < 0)
            return null;

        using var doc = JsonDocument.Parse(stdout[jsonStart..]);
        var root = doc.RootElement;

        string GetString(string name) =>
            root.TryGetProperty(name, out var p) && p.ValueKind == JsonValueKind.String ? p.GetString() ?? "" : "";

        long GetLong(string name) =>
            root.TryGetProperty(name, out var p) && p.ValueKind == JsonValueKind.Number && p.TryGetInt64(out var v) ? v : 0;

        var formatCount = 0;
        if (root.TryGetProperty("formats", out var formats) && formats.ValueKind == JsonValueKind.Array)
            formatCount = formats.GetArrayLength();

        return new VideoInfo
        {
            Id = GetString("id"),
            Title = GetString("title"),
            Uploader = GetString("uploader"),
            Channel = GetString("channel"),
            DurationSeconds = GetLong("duration"),
            ViewCount = GetLong("view_count"),
            Thumbnail = GetString("thumbnail"),
            WebpageUrl = GetString("webpage_url"),
            FormatCount = formatCount,
            IsLive = root.TryGetProperty("is_live", out var live) && live.ValueKind == JsonValueKind.True
        };
    }

    public async Task<DownloadResult> DownloadAsync(DownloadRequest request, IProgress<DownloadProgress>? progress, CancellationToken ct = default)
    {
        var ytdlp = FindYtDlp() ?? throw new InvalidOperationException("yt-dlp bulunamadı.");
        var ffmpeg = FindFfmpeg();
        var args = BuildDownloadArgs(request, ffmpeg);

        using var process = new Process();
        var psi = new ProcessStartInfo
        {
            FileName = ytdlp,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8
        };
        foreach (var arg in args)
            psi.ArgumentList.Add(arg);
        process.StartInfo = psi;
        process.Start();

        using var killRegistration = ct.Register(() =>
        {
            try
            {
                process.Kill(entireProcessTree: true);
            }
            catch
            {
            }
        });

        var files = new List<string>();
        var errors = new List<string>();

        var stdoutTask = ReadLinesAsync(process.StandardOutput, line => HandleLine(line, files, errors, progress), ct);
        var stderrTask = ReadLinesAsync(process.StandardError, line => HandleLine(line, files, errors, progress), ct);

        try
        {
            await process.WaitForExitAsync(ct);
        }
        catch (OperationCanceledException)
        {
            try
            {
                await Task.WhenAll(stdoutTask, stderrTask);
            }
            catch
            {
            }
            throw;
        }
        await Task.WhenAll(stdoutTask, stderrTask);

        if (ct.IsCancellationRequested)
            return new DownloadResult { Success = false, Error = "İptal edildi." };

        if (process.ExitCode == 0 && files.Count > 0)
            return new DownloadResult { Success = true, FilePath = files[^1] };

        var error = errors.Count > 0
            ? string.Join(" ", errors.TakeLast(2))
            : $"yt-dlp {process.ExitCode} koduyla sona erdi.";
        return new DownloadResult { Success = false, Error = error };
    }

    private static async Task ReadLinesAsync(StreamReader reader, Action<string> onLine, CancellationToken ct)
    {
        string? line;
        while ((line = await reader.ReadLineAsync(ct)) != null)
            onLine(line);
    }

    private static void HandleLine(string line, List<string> files, List<string> errors, IProgress<DownloadProgress>? progress)
    {
        const string progressPrefix = "GENMUSIC_PROGRESS:";
        const string filePrefix = "GENMUSIC_FILE:";

        if (line.StartsWith(progressPrefix, StringComparison.Ordinal))
        {
            var parts = line[progressPrefix.Length..].Split('|');
            if (parts.Length >= 6)
            {
                var percent = ParsePercent(parts[0]);
                if (percent >= 0)
                {
                    long.TryParse(parts[3], out var downloaded);
                    long.TryParse(parts[4], out var total);
                    progress?.Report(new DownloadProgress
                    {
                        Percent = percent,
                        Speed = parts[1].Trim(),
                        Eta = parts[2].Trim(),
                        DownloadedBytes = downloaded,
                        TotalBytes = total > 0 ? total : null,
                        Status = parts[5].Trim()
                    });
                }
            }
            return;
        }

        if (line.StartsWith(filePrefix, StringComparison.Ordinal))
        {
            files.Add(line[filePrefix.Length..].Trim());
            return;
        }

        if (line.Contains("[download]") && line.Contains('%'))
        {
            var match = DownloadLineRegex().Match(line);
            if (match.Success)
            {
                var percent = ParsePercent(match.Groups[1].Value);
                if (percent >= 0)
                {
                    progress?.Report(new DownloadProgress
                    {
                        Percent = percent,
                        Speed = match.Groups[4].Value + match.Groups[5].Value,
                        Eta = match.Groups[6].Value
                    });
                }
            }
            return;
        }

        if (line.Contains("ERROR", StringComparison.OrdinalIgnoreCase))
            errors.Add(line.Trim());
    }

    private static double ParsePercent(string value)
    {
        value = value.Trim().TrimEnd('%');
        return double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var result) ? result : -1;
    }

    private static List<string> BuildDownloadArgs(DownloadRequest request, string? ffmpeg)
    {
        var args = new List<string>();

        if (ffmpeg != null)
        {
            args.Add("--ffmpeg-location");
            args.Add(ffmpeg);
        }

        args.Add("--newline");
        args.Add("--progress-template");
        args.Add("GENMUSIC_PROGRESS:%(progress._percent_str)s|%(progress._speed_str)s|%(progress._eta_str)s|%(progress.downloaded_bytes)s|%(progress.total_bytes)s|%(progress.status)s");
        args.Add("--print");
        args.Add("GENMUSIC_FILE:%(filepath)s");
        args.Add("--windows-filenames");
        args.Add("--retries");
        args.Add("10");
        args.Add("--fragment-retries");
        args.Add("10");
        args.Add("--concurrent-fragments");
        args.Add("4");
        args.Add("--socket-timeout");
        args.Add("30");

        if (!request.IncludePlaylist)
            args.Add("--no-playlist");

        args.Add("-o");
        args.Add(Path.Combine(request.OutputFolder, "%(title).120s.%(ext)s"));

        if (request.EmbedMetadata)
            args.Add("--embed-metadata");

        if (request.Mode == "Audio")
        {
            args.Add("-x");
            args.Add("--audio-format");
            args.Add(request.AudioFormat);

            if (request.AudioFormat == "mp3" && request.AudioQuality != "best")
            {
                args.Add("--postprocessor-args");
                args.Add($"ffmpeg:-b:a {request.AudioQuality}k -ar 44100");
            }
            else if (request.AudioFormat is "mp3" or "m4a" or "opus" or "vorbis")
            {
                args.Add("--audio-quality");
                args.Add("0");
            }

            if (request.EmbedThumbnail && request.AudioFormat is "mp3" or "m4a" or "opus" or "vorbis")
            {
                args.Add("--embed-thumbnail");
                args.Add("--convert-thumbnails");
                args.Add("jpg");
            }
        }
        else
        {
            var format = request.Resolution == "best"
                ? "bv*+ba/b"
                : $"bv*[height<={request.Resolution}]+ba/b[height<={request.Resolution}]/b";
            args.Add("-f");
            args.Add(format);
            args.Add("--merge-output-format");
            args.Add(request.VideoFormat);
        }

        args.Add(request.Url);
        return args;
    }

    private static async Task<(int ExitCode, string StdOut, string StdErr)> RunProcessAsync(string fileName, List<string> args, CancellationToken ct)
    {
        using var process = new Process();
        var psi = new ProcessStartInfo
        {
            FileName = fileName,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8
        };
        foreach (var arg in args)
            psi.ArgumentList.Add(arg);
        process.StartInfo = psi;
        process.Start();

        using var killRegistration = ct.Register(() =>
        {
            try
            {
                process.Kill(entireProcessTree: true);
            }
            catch
            {
            }
        });

        var stdoutTask = process.StandardOutput.ReadToEndAsync(ct);
        var stderrTask = process.StandardError.ReadToEndAsync(ct);
        await process.WaitForExitAsync(ct);
        var stdout = await stdoutTask;
        var stderr = await stderrTask;
        return (process.ExitCode, stdout, stderr);
    }

    private static async Task DownloadFileAsync(string url, string destination, CancellationToken ct)
    {
        using var http = new HttpClient { Timeout = TimeSpan.FromMinutes(10) };
        using var response = await http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, ct);
        response.EnsureSuccessStatusCode();
        await using var stream = await response.Content.ReadAsStreamAsync(ct);
        await using var file = File.Create(destination);
        await stream.CopyToAsync(file, ct);
    }

    [GeneratedRegex(@"\[download\]\s+([\d.]+)%\s+of\s+~?([\d.]+)\s*([KMGT]?i?B)\s+at\s+([\d.]+)\s*([KMGT]?i?B/s)\s+ETA\s+([\d:]+)", RegexOptions.IgnoreCase)]
    private static partial Regex DownloadLineRegex();
}
