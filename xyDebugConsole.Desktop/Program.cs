using Avalonia;
using Avalonia.ReactiveUI;
using System;

namespace xyDebugConsole.Desktop;

class Program
{
    // Initialization code. Don't use any Avalonia, third-party APIs or any
    // SynchronizationContext-reliant code before AppMain is called: things aren't initialized
    // yet and stuff might break.
    [STAThread]
    public static void Main(string[] args)
    {
        // Optional Windows-only elevation, guarded internally by OperatingSystem.IsWindows().
        // Uncomment if this host application needs to run elevated:
        // WindowsElevationHelper.RequestElevationIfNeeded();

        BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
    }

    // Avalonia configuration, don't remove; also used by visual designer.
    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure<App>()
            .UsePlatformDetect()
            .WithInterFont()
            .LogToTrace();
}
