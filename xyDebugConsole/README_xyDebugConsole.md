# 🖥️ xyDebugConsole – Konsolenintegration für Avalonia GUIs

`xyDebugConsole` ist ein Teilmodul von `xyToolz` und stellt spezifische Helferklassen für Avalonia-Projekte bereit.  
Der Fokus liegt auf einer erweiterten Ausgabelogik für Textausgaben in grafischen Benutzeroberflächen sowie
einer wiederverwendbaren Debug-Konsole, die sich an einen `xyLogger`-basierten Logger anschließen lässt.

---

## 📦 Enthaltene Klassen

| Typ   | Name                  | Beschreibung |
|:------|:----------------------|:-------------|
| class | **ConsoleTextBoxWriter** | Leitet Konsolenausgabe (`Console.Write`) in eine Avalonia-`TextBox` um. Nützlich für Debug-Ausgaben in GUI-Anwendungen. |
| class | **DebugConsole** | Wiederverwendbares Fenster, das Log-/Konsolenausgaben anzeigt. Kennt keine konkrete Logger-Implementierung — nur `ILogSink`/Event-Verträge. |
| class | **DebugConsoleSink** | `xyLogger.Interfaces.ILogSink`-Implementierung, die formatierte Log-Einträge in einen `TextWriter` (z. B. `DebugConsole.Writer`) schreibt. **Primärer, dokumentierter Integrationsweg.** |
| class | **ExternalProcessMonitorWindow** | Optionales, separates Fenster: startet ein externes Programm und streamt dessen stdout/stderr. Eigenständiges Feature, unabhängig von `DebugConsole`. |

---

## 🛠️ Beispielhafte Verwendung

### Einfache Konsolenumleitung

```csharp
var writer = new ConsoleTextBoxWriter(myTextBox);
Console.SetOut(writer);
Console.WriteLine("Dies erscheint nun in der GUI!");
```

### DebugConsole an einen `xyAsyncLogger<T>` anhängen (empfohlener Standardweg)

Das ist der dokumentierte Standard-Integrationspfad für Host-Anwendungen, die `xyLogger.Loggers.xyAsyncLogger<T>`
verwenden. `DebugConsoleSink` implementiert `ILogSink` und rendert dabei sowohl einfache Nachrichten als auch
strukturierte Templates (`MessageTemplate` + `Properties`) über die vorhandenen Formatter-Abstraktionen
(`IMessageFormatter`/`IExceptionFormatter`), statt sie vorzeitig zu einem reinen String zu verflachen.

```csharp
using xyDebugConsole.Services;
using xyDebugConsole.Views;
using xyLogger.Loggers;
using xyLogger.Models;

var debugConsole = new DebugConsole();
debugConsole.Show();

var logger = new xyAsyncLogger<xyDefaultLogEntry>();
logger.AddSink(new DebugConsoleSink(debugConsole.Writer));

logger.Log("Anwendung gestartet", LogLevel.Information);
// ... beim Beenden der Anwendung:
logger.Dispose();
```

Ein vollständiges Beispiel dieser Verdrahtung inklusive korrektem Dispose-Handling befindet sich in
[`App.axaml.cs`](App.axaml.cs) dieses Projekts (`OnFrameworkInitializationCompleted`).

### Optionaler Fallback: nur die statische `xyLog`-API

Für Host-Anwendungen, die (noch) keinen `xyAsyncLogger<T>` verwenden, sondern nur die statischen
`xyLogger.Loggers.xyLog`-Events, bietet `DebugConsole` einen dünnen, klar als optional gekennzeichneten
Fallback an:

```csharp
var debugConsole = new DebugConsole();
debugConsole.Show();
debugConsole.AttachToStaticLogger(); // subscribes to xyLog.LogMessageSent / ExLogMessageSent

// ... beim Aufräumen:
debugConsole.DetachFromStaticLogger();
```

Bevorzuge die Sink-basierte Integration oben, wenn möglich — dieser Pfad existiert nur für Alt-Anwendungen,
die noch nicht auf `xyAsyncLogger<T>` migriert sind.

### Externen Prozess überwachen (separates, optionales Feature)

`ExternalProcessMonitorWindow` ist bewusst von `DebugConsole` entkoppelt — es zeigt nicht die eigenen
Log-Ausgaben der Host-Anwendung, sondern startet ein beliebiges externes Programm und streamt dessen
stdout/stderr in ein eigenes Fenster:

```csharp
var monitor = new ExternalProcessMonitorWindow();
monitor.Show();
await monitor.MonitorProcessAsync("ipconfig", arguments: null, ct: cancellationToken);
```

---

## 📁 Projektstruktur (xyDebugConsole)

```plaintext
xyDebugConsole/
├── Services/
│   ├── ConsoleTextBoxWriter.cs
│   └── DebugConsoleSink.cs
└── Views/
    ├── DebugConsole.axaml(.cs)
    └── ExternalProcessMonitorWindow.axaml(.cs)
```

---

## 📚 Abhängigkeiten

- Avalonia UI Framework
- `xyLogger` (direkte Referenz — `DebugConsoleSink` implementiert `xyLogger.Interfaces.ILogSink`)
- `xyToolz`
- Ausschließlich eigene Hilfsklassen (🛡️ NurMeineKlassen-Modus)

---

# ✅ Hinweis
Dieses Modul erweitert GUI-Projekte um Konsolenausgaben innerhalb der Benutzeroberfläche und eine an
`xyLogger` anschließbare Debug-Konsole. Beide Features (Debug-Konsole und externer Prozess-Monitor)
sind unabhängig voneinander nutzbar.
