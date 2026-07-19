using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using xyDebugConsole.Services;
using xyLogger.Loggers;

namespace xyDebugConsole.Views;

/// <summary>
/// A reusable Avalonia window that displays log/console output. Its single responsibility is
/// showing text written to it; it has no knowledge of any specific logger implementation
/// beyond the <see cref="Services.DebugConsoleSink"/> it exposes a <see cref="TextWriter"/> for,
/// and the optional static <see cref="xyLog"/> event fallback below.
/// </summary>
public partial class DebugConsole : Window, IDisposable
{
    private static readonly string[] TextFilePatterns = { "*.txt" };

    private readonly TextWriter _consoleWriter;
    private bool _disposed;

    /// <summary>
    /// Creates the window and, as a side effect, redirects the process-wide
    /// <see cref="Console.Out"/> and <see cref="Console.Error"/> to this window's output via
    /// <see cref="Console.SetOut"/>/<see cref="Console.SetError"/>. Any <c>Console.Write</c>
    /// call anywhere in the process will from this point appear in the console window. Creating
    /// more than one <see cref="DebugConsole"/> means the last one constructed wins that redirect.
    /// </summary>
    public DebugConsole()
    {
        InitializeComponent();
        _consoleWriter = new ConsoleTextBoxWriter(ConsoleOutput);
        Console.SetOut(_consoleWriter);
        Console.SetError(_consoleWriter);
    }

    /// <summary>
    /// The output surface for this console. Pass this to a
    /// <c>new DebugConsoleSink(console.Writer)</c> and attach it to a host application's
    /// <c>xyAsyncLogger&lt;T&gt;</c> via <c>AddSink</c> — this is the documented default
    /// integration path.
    /// </summary>
    public TextWriter Writer => _consoleWriter;

    /// <summary>
    /// Optional fallback for host applications that only use the static <see cref="xyLog"/>
    /// event API rather than <c>xyAsyncLogger&lt;T&gt;</c>. Prefer wiring a
    /// <see cref="Services.DebugConsoleSink"/> to an <c>xyAsyncLogger&lt;T&gt;</c> instead.
    /// </summary>
    public void AttachToStaticLogger()
    {
        xyLog.LogMessageSent += OnStaticLogMessageReceived;
        xyLog.ExLogMessageSent += OnStaticExLogMessageReceived;
    }

    /// <summary>
    /// Detaches the optional static-logger fallback subscribed via <see cref="AttachToStaticLogger"/>.
    /// </summary>
    public void DetachFromStaticLogger()
    {
        xyLog.LogMessageSent -= OnStaticLogMessageReceived;
        xyLog.ExLogMessageSent -= OnStaticExLogMessageReceived;
    }

    private void OnStaticLogMessageReceived(string message, string? callerName) => AppendText(message);

    private void OnStaticExLogMessageReceived(string message, string? callerName) => AppendText(message);

    /// <summary>
    /// Appends a line of text to the console output on the UI thread.
    /// </summary>
    public void AppendText(string message)
    {
        Dispatcher.UIThread.InvokeAsync(() =>
        {
            ConsoleOutput.Text += message + Environment.NewLine;
            ConsoleOutput.CaretIndex = ConsoleOutput.Text.Length;
            ScrollToEnd();
        });
    }

    private void ScrollToEnd()
    {
        if (this.FindControl<ScrollViewer>("ScrollViewer") is { } scrollViewer)
        {
            scrollViewer.Offset = new Avalonia.Vector(0, scrollViewer.Extent.Height);
        }
    }

    private void BtnClear_Click(object? sender, RoutedEventArgs e)
    {
        ConsoleOutput.Text = string.Empty;
    }

    private async void BtnExport_Click(object? sender, RoutedEventArgs e)
    {
        try
        {
            await ExportAsync();
        }
        catch (IOException ex)
        {
            AppendText($"[Export failed] {ex.Message}");
        }
        catch (UnauthorizedAccessException ex)
        {
            AppendText($"[Export failed] {ex.Message}");
        }
    }

    /// <summary>
    /// Exports the current console content to a file chosen via the platform's storage provider.
    /// </summary>
    public async Task ExportAsync(CancellationToken ct = default)
    {
        var topLevel = TopLevel.GetTopLevel(this);
        if (topLevel?.StorageProvider is not { } storageProvider)
        {
            AppendText("[Export failed] No storage provider available on this platform.");
            return;
        }

        var file = await storageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = "Export Console Output",
            SuggestedFileName = "console-output.txt",
            FileTypeChoices = new[]
            {
                new FilePickerFileType("Text Files") { Patterns = TextFilePatterns },
                FilePickerFileTypes.All,
            },
        });

        if (file is null)
        {
            return;
        }

        await using var stream = await file.OpenWriteAsync();
        await using var writer = new StreamWriter(stream);
        await writer.WriteAsync(ConsoleOutput.Text.AsMemory(), ct);
    }

    /// <summary>
    /// Disposes this window's console writer when the window closes; see <see cref="Dispose()"/>.
    /// </summary>
    protected override void OnClosed(EventArgs e)
    {
        Dispose();
        base.OnClosed(e);
    }

    /// <summary>
    /// Disposes the window's own <see cref="ConsoleTextBoxWriter"/>. Called automatically when the
    /// window closes (see <see cref="OnClosed"/>); callers do not need to call this manually in the
    /// normal Show/close lifecycle.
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
        if (_disposed)
        {
            return;
        }

        if (disposing)
        {
            _consoleWriter.Dispose();
        }

        _disposed = true;
    }
}
