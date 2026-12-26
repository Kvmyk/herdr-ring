using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace HerdrRing.Core;

/// <summary>Brings the Herdr window to the front. Windows may refuse this to a background process.</summary>
[SupportedOSPlatform("windows")]
public static partial class HerdrWindow
{
    private const int SwRestore = 9;

    /// <summary>Returns how it went, for the log.</summary>
    public static async Task<string> RaiseAsync()
    {
        var window = Process.GetProcessesByName("herdr-app").Select(p => p.MainWindowHandle).FirstOrDefault(h => h != 0);
        if (window == 0)
        {
            return "no Herdr window";
        }

        if (IsIconic(window))
        {
            ShowWindow(window, SwRestore);
        }

        SetForegroundWindow(window);
        await Task.Delay(200);
        if (GetForegroundWindow() == window)
        {
            return "raised";
        }

        // Launching herdr-app while it runs only raises the existing window.
        Process.Start(new ProcessStartInfo(HerdrPaths.AppExe) { UseShellExecute = true })?.Dispose();
        await Task.Delay(700);
        return GetForegroundWindow() == window ? "raised through herdr-app" : "Windows refused to raise the window";
    }

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool SetForegroundWindow(nint window);

    [LibraryImport("user32.dll")]
    private static partial nint GetForegroundWindow();

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool IsIconic(nint window);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool ShowWindow(nint window, int command);
}
