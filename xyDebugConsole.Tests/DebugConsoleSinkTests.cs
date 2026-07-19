using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using xyDebugConsole.Services;
using xyLogger.Models;
using Xunit;

namespace xyDebugConsole.Tests;

public class DebugConsoleSinkTests
{
    private static xyDefaultLogEntry CreateEntry(string message, LogLevel level, Exception? exception = null) =>
        new(source_: nameof(DebugConsoleSinkTests), level_: level, message_: message, timestamp_: DateTimeOffset.UtcNow, exception_: exception!, callerFile_: null!, callerLine_: 0);

    [Fact]
    public void Constructor_NullWriter_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => new DebugConsoleSink(null!));
    }

    [Fact]
    public async Task WriteAsync_NullEntry_Throws()
    {
        using var stringWriter = new StringWriter();
        var sink = new DebugConsoleSink(stringWriter);

        await Assert.ThrowsAsync<ArgumentNullException>(() => sink.WriteAsync(null!));
    }

    [Fact]
    public async Task WriteAsync_PlainMessage_WritesFormattedMessageToWriter()
    {
        using var stringWriter = new StringWriter();
        var sink = new DebugConsoleSink(stringWriter);
        var entry = CreateEntry("hello world", LogLevel.Information);

        await sink.WriteAsync(entry);

        Assert.Contains("hello world", stringWriter.ToString());
    }

    [Fact]
    public async Task WriteAsync_BelowMinimumLevel_WritesNothing()
    {
        using var stringWriter = new StringWriter();
        var sink = new DebugConsoleSink(stringWriter) { MinimumLevel = LogLevel.Warning };
        var entry = CreateEntry("should be suppressed", LogLevel.Debug);

        await sink.WriteAsync(entry);

        Assert.Equal(string.Empty, stringWriter.ToString());
    }

    [Fact]
    public async Task WriteAsync_TemplateWithProperties_RendersTemplateBeforeFormatting()
    {
        using var stringWriter = new StringWriter();
        var sink = new DebugConsoleSink(stringWriter);
        var entry = new xyDefaultLogEntry(
            source_: nameof(DebugConsoleSinkTests),
            level_: LogLevel.Information,
            message_: "fallback message that should not be used",
            timestamp_: DateTimeOffset.UtcNow,
            exception_: null!,
            callerFile_: null!,
            callerLine_: 0)
        {
            MessageTemplate = "User {UserId} logged in",
            Properties = new Dictionary<string, object?> { ["UserId"] = 42 },
        };

        await sink.WriteAsync(entry);

        var output = stringWriter.ToString();
        Assert.Contains("42", output);
        Assert.DoesNotContain("fallback message", output);
    }

    [Fact]
    public async Task WriteAsync_EntryWithException_UsesExceptionFormatter()
    {
        using var stringWriter = new StringWriter();
        var sink = new DebugConsoleSink(stringWriter);
        var entry = CreateEntry("boom", LogLevel.Error, new InvalidOperationException("boom"));

        await sink.WriteAsync(entry);

        Assert.Contains("InvalidOperationException", stringWriter.ToString());
    }

    [Theory]
    [InlineData(LogLevel.Trace, LogLevel.Debug, false)]
    [InlineData(LogLevel.Debug, LogLevel.Debug, true)]
    [InlineData(LogLevel.Error, LogLevel.Debug, true)]
    public void IsEnabled_ComparesAgainstMinimumLevel(LogLevel level, LogLevel minimum, bool expected)
    {
        using var stringWriter = new StringWriter();
        var sink = new DebugConsoleSink(stringWriter) { MinimumLevel = minimum };

        Assert.Equal(expected, sink.IsEnabled(level));
    }
}
