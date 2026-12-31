using System.Collections.ObjectModel;
using Microsoft.UI.Dispatching;
using GenMusic.App.Models;

namespace GenMusic.App.Services;

public sealed class DownloadManager
{
    private readonly YtDlpService _ytDlp;
    private readonly DispatcherQueue _dispatcher;
    private readonly Dictionary<Guid, DownloadRequest> _requests = new();
    private readonly Dictionary<Guid, CancellationTokenSource> _cts = new();
    private readonly Queue<DownloadItem> _pending = new();
    private readonly object _lock = new();
    private int _running;

    public DownloadManager(YtDlpService ytDlp, DispatcherQueue dispatcher)
    {
        _ytDlp = ytDlp;
        _dispatcher = dispatcher;
    }

    public ObservableCollection<DownloadItem> Items { get; } = new();

    public int MaxConcurrency { get; set; } = 3;

    public void Enqueue(DownloadItem item, DownloadRequest request)
    {
        Items.Add(item);
        lock (_lock)
        {
            _requests[item.Id] = request;
            _pending.Enqueue(item);
        }
        _ = PumpAsync();
    }

    public void Cancel(Guid id)
    {
        lock (_lock)
        {
            if (_cts.TryGetValue(id, out var cts))
                cts.Cancel();

            var item = Items.FirstOrDefault(i => i.Id == id);
            if (item != null && item.Status == DownloadStatus.Queued)
            {
                var remaining = _pending.Where(p => p.Id != id).ToArray();
                _pending.Clear();
                foreach (var p in remaining)
                    _pending.Enqueue(p);
                _requests.Remove(id);
                Update(() =>
                {
                    item.Status = DownloadStatus.Cancelled;
                    item.Error = "Kuyruktan çıkarıldı.";
                });
            }
        }
    }

    public void ClearFinished()
    {
        for (var i = Items.Count - 1; i >= 0; i--)
        {
            var status = Items[i].Status;
            if (status is DownloadStatus.Completed or DownloadStatus.Failed or DownloadStatus.Cancelled)
                Items.RemoveAt(i);
        }
    }

    private Task PumpAsync()
    {
        while (true)
        {
            DownloadItem? next = null;
            lock (_lock)
            {
                if (_running < MaxConcurrency && _pending.Count > 0)
                {
                    next = _pending.Dequeue();
                    _running++;
                }
            }
            if (next == null)
                return Task.CompletedTask;
            _ = RunItemAsync(next);
        }
    }

    private async Task RunItemAsync(DownloadItem item)
    {
        var cts = new CancellationTokenSource();
        lock (_lock) _cts[item.Id] = cts;
        try
        {
            Update(() => item.Status = DownloadStatus.Downloading);
            var request = _requests[item.Id];
            var progress = new Progress<DownloadProgress>(p => Update(() =>
            {
                item.Progress = p.Percent;
                item.Speed = p.Speed;
                item.Eta = p.Eta;
            }));
            var result = await _ytDlp.DownloadAsync(request, progress, cts.Token);
            if (result.Success)
            {
                Update(() =>
                {
                    item.Status = DownloadStatus.Completed;
                    item.FilePath = result.FilePath;
                    item.Progress = 100;
                    item.CompletedAt = DateTime.Now;
                });
            }
            else if (cts.IsCancellationRequested)
            {
                Update(() =>
                {
                    item.Status = DownloadStatus.Cancelled;
                    item.Error = "İptal edildi.";
                });
            }
            else
            {
                Update(() =>
                {
                    item.Status = DownloadStatus.Failed;
                    item.Error = result.Error;
                });
            }
        }
        catch (OperationCanceledException)
        {
            Update(() =>
            {
                item.Status = DownloadStatus.Cancelled;
                item.Error = "İptal edildi.";
            });
        }
        catch (Exception ex)
        {
            Update(() =>
            {
                item.Status = DownloadStatus.Failed;
                item.Error = ex.Message;
            });
        }
        finally
        {
            lock (_lock)
            {
                _cts.Remove(item.Id);
                _requests.Remove(item.Id);
                _running--;
            }
            _ = PumpAsync();
        }
    }

    private void Update(Action action)
    {
        if (!_dispatcher.TryEnqueue(() => action()))
            action();
    }
}
