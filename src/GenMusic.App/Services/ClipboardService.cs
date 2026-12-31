using Microsoft.UI.Dispatching;
using Windows.ApplicationModel.DataTransfer;
using GenMusic.App.Helpers;

namespace GenMusic.App.Services;

public sealed class ClipboardService : IDisposable
{
    private readonly DispatcherQueue _dispatcher;
    private readonly System.Threading.Timer _timer;
    private string _lastUrl = "";
    private bool _checking;
    private bool _disposed;

    public ClipboardService(DispatcherQueue dispatcher)
    {
        _dispatcher = dispatcher;
        Clipboard.ContentChanged += OnContentChanged;
        _timer = new System.Threading.Timer(_ => _ = CheckAsync(), null, TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(1));
    }

    public bool AutoPasteEnabled { get; set; } = true;

    public event Action<string>? YouTubeUrlDetected;

    private void OnContentChanged(object? sender, DataPackageViewChangedEventArgs e)
        => _ = CheckAsync();

    private async Task CheckAsync()
    {
        if (_disposed || !AutoPasteEnabled || _checking)
            return;
        _checking = true;
        try
        {
            var content = Clipboard.GetContent();
            if (!content.Contains(StandardDataFormats.Text))
                return;
            var text = await content.GetTextAsync();
            var url = UrlHelper.ExtractYouTubeUrl(text);
            if (url != null && !string.Equals(url, _lastUrl, StringComparison.OrdinalIgnoreCase))
            {
                _lastUrl = url;
                _dispatcher.TryEnqueue(() => YouTubeUrlDetected?.Invoke(url));
            }
        }
        catch
        {
            // Pano başka uygulama tarafından kilitli olabilir; sessizce geç.
        }
        finally
        {
            _checking = false;
        }
    }

    public void Dispose()
    {
        _disposed = true;
        _timer.Dispose();
        Clipboard.ContentChanged -= OnContentChanged;
    }
}
