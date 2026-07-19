using System;
using System.Diagnostics;
using System.Runtime.Versioning;
using System.Security.Principal;
using xyLogger.Loggers;

namespace xyDebugConsole.Desktop;

/// <summary>
/// Optional, Windows-only administrator-elevation support. Never call this from the
/// cross-platform startup path — every entry point is guarded by
/// <see cref="OperatingSystem.IsWindows"/> so this type is a no-op on Linux/macOS.
/// </summary>
public static class WindowsElevationHelper
{
    /// <summary>
    /// If not already running elevated, relaunches the current process with an administrator
    /// elevation request ("runas"). Does nothing on non-Windows platforms.
    /// </summary>
    public static void RequestElevationIfNeeded()
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        if (!IsRunningAsAdministrator())
        {
            RequestAdministratorPrivileges();
        }
    }

    [SupportedOSPlatform("windows")]
    private static bool IsRunningAsAdministrator()
    {
        var identity = WindowsIdentity.GetCurrent();
        var principal = new WindowsPrincipal(identity);
        return principal.IsInRole(WindowsBuiltInRole.Administrator);
    }

    [SupportedOSPlatform("windows")]
    private static void RequestAdministratorPrivileges()
    {
        var exeName = Environment.ProcessPath;
        var startInfo = new ProcessStartInfo(exeName!)
        {
            UseShellExecute = true,
            Verb = "runas",
        };

        try
        {
            Process.Start(startInfo);
        }
        catch (System.ComponentModel.Win32Exception ex)
        {
            xyLog.ExLog(ex);
        }
    }
}
