using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Themes.Fluent;

namespace Xcsf.Navigation.Desktop;

internal static class Program
{
    [STAThread]
    public static void Main(string[] args)
    {
        if (args.Length > 1 && args[0] == "--frame")
        {
            World.Offline.Shot(args);
            return;
        }
        AppBuilder.Configure<LabApp>().UsePlatformDetect().StartWithClassicDesktopLifetime(args);
    }
}
public sealed class LabApp : Avalonia.Application
{
    public override void Initialize()
    {
        RequestedThemeVariant = Avalonia.Styling.ThemeVariant.Light;
        Styles.Add(new FluentTheme());
    }
    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            desktop.MainWindow = new LabWindow(desktop.Args ?? []);
        base.OnFrameworkInitializationCompleted();
    }
}
