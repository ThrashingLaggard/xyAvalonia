using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Data.Core;
using Avalonia.Data.Core.Plugins;
using System;
using System.Linq;
using Avalonia.Markup.Xaml;
using xyDebugConsole.Services;
using xyDebugConsole.ViewModels;
using xyDebugConsole.Views;
using xyLogger.Loggers;
using xyLogger.Models;

namespace xyDebugConsole;

/// <summary>
/// This project's own demo/host application. Shows the recommended wiring: a
/// <c>MainWindow</c>, a <see cref="Views.DebugConsole"/>, and a <c>xyAsyncLogger&lt;T&gt;</c>
/// with a <see cref="DebugConsoleSink"/> attached. A consuming application typically writes its
/// own <c>Application</c> subclass rather than reusing this one directly.
/// </summary>
public partial class App : Application, IDisposable
{
    /// <summary>
    /// The host application's logger. Kept alive for the lifetime of the app so its attached
    /// sinks (see <see cref="DebugConsoleSink"/>) keep receiving entries.
    /// </summary>
    private xyAsyncLogger<xyDefaultLogEntry>? _logger;

    /// <summary>
    /// The sink attached to <see cref="_logger"/>; kept so it can be disposed alongside the logger.
    /// </summary>
    private DebugConsoleSink? _debugConsoleSink;

    /// <inheritdoc />
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    /// <inheritdoc />
    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            // Avoid duplicate validations from both Avalonia and the CommunityToolkit.
            // More info: https://docs.avaloniaui.net/docs/guides/development-guides/data-validation#manage-validationplugins
            DisableAvaloniaDataAnnotationValidation();

            desktop.MainWindow = new MainWindow
            {
                DataContext = new MainWindowViewModel(),
            };

            // DebugConsole's lifetime is framework-managed: it disposes itself in OnClosed
            // (see DebugConsole.OnClosed), not deterministically at this call site.
#pragma warning disable CA2000
            var debug = new DebugConsole();
#pragma warning restore CA2000
            debug.Show();

            // Documented default integration: attach the debug console as a sink on the
            // app's xyAsyncLogger<T> rather than wiring the console to the static xyLog API.
            _logger = new xyAsyncLogger<xyDefaultLogEntry>();
            _debugConsoleSink = new DebugConsoleSink(debug.Writer);
            _logger.AddSink(_debugConsoleSink);

            desktop.Exit += (_, _) => Dispose();
        }

        base.OnFrameworkInitializationCompleted();
    }

    private static void DisableAvaloniaDataAnnotationValidation()
    {
        // Get an array of plugins to remove
        var dataValidationPluginsToRemove =
            BindingPlugins.DataValidators.OfType<DataAnnotationsValidationPlugin>().ToArray();

        // remove each entry found
        foreach (var plugin in dataValidationPluginsToRemove)
        {
            BindingPlugins.DataValidators.Remove(plugin);
        }
    }

    /// <summary>
    /// Disposes the sink and logger created in <see cref="OnFrameworkInitializationCompleted"/>.
    /// </summary>
    public void Dispose()
    {
        Dispose(disposing: true);
        GC.SuppressFinalize(this);
    }

    /// <inheritdoc cref="Dispose()"/>
    /// <param name="disposing"><see langword="true"/> if called from <see cref="Dispose()"/>.</param>
    protected virtual void Dispose(bool disposing)
    {
        if (disposing)
        {
            _debugConsoleSink?.Dispose();
            _logger?.Dispose();
        }
    }
}