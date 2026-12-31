using Microsoft.UI.Xaml;

namespace GenMusic.App;

public partial class App : Application
{
    private Window? _window;

    public App()
    {
        InitializeComponent();
        Resources["BoolToVis"] = new Helpers.BoolToVisibilityConverter();
    }

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        _window = new MainWindow();
        _window.Activate();
    }
}
