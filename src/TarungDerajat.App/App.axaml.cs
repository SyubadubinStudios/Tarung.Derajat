using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;

namespace TarungDerajat.App;

public partial class App : Application
{
    public static string? UiScreenshotOutputDir { get; set; }

    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var win = new MainWindow();
            desktop.MainWindow = win;

            if (!string.IsNullOrEmpty(UiScreenshotOutputDir))
            {
                string dir = UiScreenshotOutputDir;
                win.Opened += async (_, _) => await win.CaptureAvaloniaUiScreenshotsAsync(dir);
            }
        }
        base.OnFrameworkInitializationCompleted();
    }
}
