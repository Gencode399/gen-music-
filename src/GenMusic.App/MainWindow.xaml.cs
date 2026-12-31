using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using Windows.Storage.Pickers;
using WinRT.Interop;
using GenMusic.App.Models;
using GenMusic.App.ViewModels;

namespace GenMusic.App;

public sealed partial class MainWindow : Window
{
    public MainViewModel ViewModel { get; } = new();

    public MainWindow()
    {
        InitializeComponent();
        SystemBackdrop = new MicaBackdrop();
        Title = "GenMusic — Şarkı İndirici";
        RootGrid.DataContext = ViewModel;
        ViewModel.VideoInfoLoaded += OnVideoInfoLoaded;
        ViewModel.DetectedUrl += OnDetectedUrl;
    }

    private void OnVideoInfoLoaded(VideoInfo info)
    {
        if (!string.IsNullOrWhiteSpace(info.Thumbnail))
        {
            try
            {
                ThumbImage.Source = new BitmapImage(new Uri(info.Thumbnail));
            }
            catch
            {
                // Küçük resim yüklenemezse sessizce geç.
            }
        }
    }

    private void OnDetectedUrl(string url)
    {
        DetectedTip.IsOpen = true;
        UrlBox.Focus(FocusState.Programmatic);
    }

    private async void FetchButton_Click(object sender, RoutedEventArgs e)
        => await ViewModel.FetchInfoAsync();

    private async void PasteButton_Click(object sender, RoutedEventArgs e)
        => await ViewModel.PasteFromClipboardAsync();

    private void DownloadButton_Click(object sender, RoutedEventArgs e)
        => ViewModel.StartDownload();

    private void OpenFolderButton_Click(object sender, RoutedEventArgs e)
        => ViewModel.OpenDownloadFolder();

    private void ClearFinishedButton_Click(object sender, RoutedEventArgs e)
        => ViewModel.ClearFinished();

    private async void UpdateToolsButton_Click(object sender, RoutedEventArgs e)
        => await ViewModel.UpdateToolsAsync();

    private async void BrowseButton_Click(object sender, RoutedEventArgs e)
    {
        var picker = new FolderPicker();
        InitializeWithWindow.Initialize(picker, WindowNative.GetWindowHandle(this));
        picker.SuggestedStartLocation = PickerLocationId.MusicLibrary;
        picker.FileTypeFilter.Add("*");
        var folder = await picker.PickSingleFolderAsync();
        if (folder != null)
            ViewModel.DownloadFolder = folder.Path;
    }

    private void CancelItemButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button button && button.DataContext is DownloadItem item)
            ViewModel.CancelItem(item.Id);
    }

    private void PlayItemButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button button && button.DataContext is DownloadItem item)
            ViewModel.PlayItem(item);
    }

    private void RevealItemButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button button && button.DataContext is DownloadItem item)
            ViewModel.RevealItem(item);
    }
}
