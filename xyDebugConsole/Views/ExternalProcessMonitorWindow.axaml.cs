using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Threading;
using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using xyDebugConsole.Services;
using xyLogger.Helpers.Formatters;

namespace xyDebugConsole.Views;

/// <summary>
/// Optional window that starts an external process by path and streams its stdout/stderr
/// into its own console output. This is a separate feature from displaying the host
/// application's own log output (see <see cref="DebugConsole"/>), so it does not depend
/// on <see cref="DebugConsole"/> or any concrete host window type.
/// </summary>
public partial class ExternalProcessMonitorWindow : Window, IDisposable
{
    private readonly TextWriter _consoleWriter;
    private CancellationTokenSource? _monitoringCts;
    private bool _disposed;

    /// <summary>
    /// Creates the window with its own, independent console output; does not read or write
    /// anything from a <see cref="DebugConsole"/>.
    /// </summary>
    public ExternalProcessMonitorWindow()
    {
        InitializeComponent();
        _consoleWriter = new ConsoleTextBoxWriter(ConsoleOutput);
    }

    /// <summary>
    /// Starts <paramref name="programPath"/> (optionally with <paramref name="arguments"/>) and
    /// streams its stdout/stderr into the console until the process exits or <paramref name="ct"/>
    /// is cancelled. If this window has an <c>Owner</c>, that owner is hidden for
    /// the duration of the monitored process and shown again once it exits or the call is
    /// cancelled. Cancelling <paramref name="ct"/> stops waiting for the process but does not
    /// kill it; pass the same <see cref="CancellationTokenSource"/> you cancel from the window's
    /// own Cancel button to stop waiting in both places consistently.
    /// </summary>
    /// <param name="programPath">Path to (or name of) the executable to start.</param>
    /// <param name="arguments">Optional command-line arguments passed to the process as-is.</param>
    /// <param name="ct">Token that stops waiting for the process to exit when cancelled.</param>
    public async Task MonitorProcessAsync(string programPath, string? arguments = null, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(programPath);

        // Hide whichever window owns this monitor, if any, without assuming a concrete window type.
        Owner?.Hide();

        using var process = new Process
        {
            StartInfo = new ProcessStartInfo
            {
                FileName = programPath,
                Arguments = arguments ?? string.Empty,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true,
            }
        };

        process.OutputDataReceived += async (_, e) => await WriteLineAsync(e.Data, isError: false, ct);
        process.ErrorDataReceived += async (_, e) => await WriteLineAsync(e.Data, isError: true, ct);

        process.Start();
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();

        try
        {
            await process.WaitForExitAsync(ct);
        }
        finally
        {
            Owner?.Show();
        }
    }

    private async Task WriteLineAsync(string? data, bool isError, CancellationToken ct)
    {
        if (string.IsNullOrEmpty(data))
        {
            return;
        }

        string formatted = isError
            ? xyLogFormatter.FormatExceptionDetails(new InvalidOperationException(data))
            : xyLogFormatter.FormatMessageForLogging(data);

        ct.ThrowIfCancellationRequested();
        await _consoleWriter.WriteAsync(formatted);
    }

    private async void Btn_StartMonitoringClick(object? sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(txt_ProgramPath.Text))
        {
            await _consoleWriter.WriteAsync("Please enter a valid program path.");
            return;
        }

        _monitoringCts?.Cancel();
        _monitoringCts = new CancellationTokenSource();

        try
        {
            await MonitorProcessAsync(txt_ProgramPath.Text, txt_ProgramArguments.Text, _monitoringCts.Token);
        }
        catch (OperationCanceledException)
        {
            // Monitoring was cancelled via the Cancel button, a new start request, or window close.
        }
        catch (System.ComponentModel.Win32Exception ex)
        {
            await Dispatcher.UIThread.InvokeAsync(() => _consoleWriter.WriteAsync($"Failed to start process: {ex.Message}"));
        }
    }

    private void Btn_CancelMonitoringClick(object? sender, RoutedEventArgs e)
    {
        _monitoringCts?.Cancel();
    }

    /// <summary>
    /// Cancels any running monitor and disposes this window's resources when it closes; see
    /// <see cref="Dispose()"/>.
    /// </summary>
    protected override void OnClosed(EventArgs e)
    {
        Dispose();
        base.OnClosed(e);
    }

    /// <summary>
    /// Cancels any in-flight <see cref="MonitorProcessAsync"/> call and disposes the window's own
    /// resources. Called automatically when the window closes (see <see cref="OnClosed"/>); callers
    /// do not need to call this manually in the normal Show/close lifecycle.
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
            _monitoringCts?.Cancel();
            _monitoringCts?.Dispose();
            _consoleWriter.Dispose();
        }

        _disposed = true;
    }
}
