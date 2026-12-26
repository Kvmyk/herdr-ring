using System.Diagnostics;

namespace HerdrRing.Core;

/// <summary>Drives the Herdr window through the herdr-app command line.</summary>
public static class HerdrApp
{
    public static string ExePath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "herdr-app", "herdr-app.exe");

    /// <summary>Shows the agent's pane. Returns null on success, otherwise what went wrong.</summary>
    public static async Task<string?> FocusAgentAsync(string terminal)
    {
        var start = new ProcessStartInfo(ExePath)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        foreach (var arg in new[] { "do", "agent.focus", "--terminal", terminal })
        {
            start.ArgumentList.Add(arg);
        }

        try
        {
            using var process = Process.Start(start)!;
            using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            var output = process.StandardOutput.ReadToEndAsync(limit.Token);
            var error = process.StandardError.ReadToEndAsync(limit.Token);
            try
            {
                await process.WaitForExitAsync(limit.Token);
                var text = (await output + await error).Trim();
                return process.ExitCode == 0 ? null : $"exit {process.ExitCode}: {text}";
            }
            catch (OperationCanceledException)
            {
                process.Kill();
                return "herdr-app did not answer within 5 s";
            }
        }
        catch (Exception e) when (e is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            return $"cannot run herdr-app: {e.Message}";
        }
    }
}
