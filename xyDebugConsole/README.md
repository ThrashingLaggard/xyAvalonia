# xyDebugConsole

A few Avalonia building blocks for making debug output visible somewhere: a window that shows
logs, and one that starts an external program and captures its output. Part of `xyToolz`.

## Installation

```bash
dotnet add package xyDebugConsole
```

## What's in it

- `DebugConsole` – a window that shows whatever gets written into it. It has no idea where the
  logs actually come from, it only knows `ILogSink` and a couple of events.
- `DebugConsoleSink` – the bridge to `xyLogger`. Implements `ILogSink` and writes formatted log
  entries into a `TextWriter`. This is what hooks the console up to a logger.
- `ExternalProcessMonitorWindow` – its own window, starts a program and shows its stdout/stderr.
  Has nothing to do with `DebugConsole`, works on its own.
- `ConsoleTextBoxWriter` – small helper that redirects `Console.Write` calls into an Avalonia
  `TextBox`.

## Usage

Hooking the console up to a `xyAsyncLogger<T>`:

```csharp
using xyDebugConsole.Services;
using xyDebugConsole.Views;
using xyLogger.Loggers;
using xyLogger.Models;

var debugConsole = new DebugConsole();
debugConsole.Show();

var logger = new xyAsyncLogger<xyDefaultLogEntry>();
logger.AddSink(new DebugConsoleSink(debugConsole.Writer));

logger.Log("App started", LogLevel.Information);
```

For apps that haven't moved to `xyAsyncLogger<T>` yet and still use the static `xyLog` events,
`debugConsole.AttachToStaticLogger()` also works — more of a stopgap for legacy code than
something to reach for by default.

Monitoring a program, independent of the debug console:

```csharp
var monitor = new ExternalProcessMonitorWindow();
monitor.Show();
await monitor.MonitorProcessAsync("ipconfig");
```

## Requirements

.NET 8, Avalonia. Runs on Windows, Linux, and macOS.
