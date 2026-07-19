using Microsoft.Extensions.Logging;
using System;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using xyLogger.Helpers;
using xyLogger.Helpers.Formatters;
using xyLogger.Interfaces;
using xyLogger.Models;

namespace xyDebugConsole.Services;

/// <summary>
/// An <see cref="ILogSink"/> that writes formatted log entries into a debug console's
/// <see cref="TextWriter"/>. This is the primary, documented integration path for a host
/// application using <c>xyLogger.Loggers.xyAsyncLogger&lt;T&gt;</c>: attach it via
/// <c>logger.AddSink(new DebugConsoleSink(consoleWriter))</c>.
/// </summary>
public sealed class DebugConsoleSink : ILogSink
{
    [SuppressMessage("Usage", "CA2213:Disposable fields should be disposed",
        Justification = "The sink is handed an externally-owned writer (e.g. DebugConsole.Writer) and " +
                         "must not dispose it -- the console window controls that writer's lifetime, " +
                         "not the sink. See the constructor's remarks.")]
    private readonly TextWriter _writer;
    private readonly IMessageFormatter _messageFormatter;
    private readonly IExceptionFormatter _exceptionFormatter;

    /// <summary>
    /// The lowest <see cref="LogLevel"/> this sink writes. Entries below this level are dropped
    /// in <see cref="IsEnabled"/>/<see cref="WriteAsync"/>. Defaults to <see cref="LogLevel.Debug"/>.
    /// </summary>
    public LogLevel MinimumLevel { get; set; } = LogLevel.Debug;

    /// <summary>
    /// Creates a sink that writes into <paramref name="writer"/>. The sink does not own
    /// <paramref name="writer"/> and never disposes it.
    /// </summary>
    /// <param name="writer">The output surface (e.g. a <c>ConsoleTextBoxWriter</c>) to write formatted entries into.</param>
    /// <param name="messageFormatter">Formatter used for plain/templated messages. Defaults to <see cref="xyDefaultMessageFormatter"/>.</param>
    /// <param name="exceptionFormatter">Formatter used for entries carrying an exception. Defaults to <see cref="xyDefaultExceptionFormatter"/>.</param>
    public DebugConsoleSink(TextWriter writer, IMessageFormatter? messageFormatter = null, IExceptionFormatter? exceptionFormatter = null)
    {
        ArgumentNullException.ThrowIfNull(writer);

        _writer = writer;
        _messageFormatter = messageFormatter ?? new xyDefaultMessageFormatter();
        _exceptionFormatter = exceptionFormatter ?? new xyDefaultExceptionFormatter();
    }

    /// <summary>
    /// Returns whether a given <paramref name="level"/> meets or exceeds <see cref="MinimumLevel"/>.
    /// </summary>
    public bool IsEnabled(LogLevel level) => level >= MinimumLevel;

    /// <summary>
    /// Formats <paramref name="entry"/> and writes it to the configured <see cref="TextWriter"/>,
    /// followed by a line break. Entries below <see cref="MinimumLevel"/> are silently skipped.
    /// Entries carrying an <see cref="xyDefaultLogEntry.Exception"/> are formatted via the
    /// exception formatter; entries with a <see cref="xyDefaultLogEntry.MessageTemplate"/> and
    /// <see cref="xyDefaultLogEntry.Properties"/> are rendered through <c>xyLogTemplate.Render</c>
    /// before being formatted, so structured data is preserved rather than flattened early.
    /// </summary>
    /// <param name="entry">The log entry to write. Must not be <see langword="null"/>.</param>
    /// <param name="ct">Cancellation token checked before writing.</param>
    public async Task WriteAsync(xyDefaultLogEntry entry, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(entry);

        if (!IsEnabled(entry.Level))
        {
            return;
        }

        ct.ThrowIfCancellationRequested();

        string formatted = entry.Exception is not null
            ? _exceptionFormatter.FormatExceptionDetails(entry.Exception, entry.Message, entry.Level, callerFile: entry.CallerFile, callerLine: entry.CallerLine)
            : FormatMessage(entry);

        await _writer.WriteAsync(formatted.AsMemory(), ct).ConfigureAwait(false);
        await _writer.WriteLineAsync().ConfigureAwait(false);
    }

    /// <summary>
    /// Flushes the underlying <see cref="TextWriter"/>.
    /// </summary>
    public Task FlushAsync(CancellationToken ct = default) => _writer.FlushAsync(ct);

    /// <summary>
    /// Does nothing: the sink does not own the writer's lifetime (see the constructor), so there
    /// is nothing for it to dispose. Safe to call regardless.
    /// </summary>
    public void Dispose()
    {
    }

    private string FormatMessage(xyDefaultLogEntry entry)
    {
        // Render structured template + properties before formatting, rather than flattening
        // to a plain string earlier (e.g. in the caller).
        string content = !string.IsNullOrEmpty(entry.MessageTemplate) && entry.Properties is { Count: > 0 }
            ? xyLogTemplate.Render(entry.MessageTemplate, entry.Properties)
            : entry.Message;

        return _messageFormatter.FormatMessageForLogging(content, entry.Level, callerFile: entry.CallerFile, callerLine: entry.CallerLine);
    }
}
