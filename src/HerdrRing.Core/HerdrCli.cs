using System.ComponentModel;
using System.Diagnostics;
using System.Text;
using System.Text.Json;

namespace HerdrRing.Core;

/// <summary>Code is the exit code, or -1 when the command could not run or did not finish.</summary>
public sealed record CliResult(int Code, string Text);

public interface IHerdrCli
{
    bool IsInstalled { get; }

    /// <summary>Whether the Herdr window exists. Agents can run without it.</summary>
    bool IsRunning { get; }

    void Launch();

    Task<CliResult> RunAsync(params string[] args);
}

/// <summary>Drives the Herdr window through the herdr-app command line.</summary>
public sealed class HerdrCli(string? exe = null, TimeSpan? timeout = null) : IHerdrCli
{
    private readonly string _exe = exe ?? HerdrPaths.AppExe;
    private readonly TimeSpan _timeout = timeout ?? TimeSpan.FromSeconds(5);

    public bool IsInstalled => File.Exists(_exe);

    public bool IsRunning
    {
        get
        {
            var processes = Process.GetProcessesByName("herdr-app");
            try
            {
                return processes.Any(p => p.MainWindowHandle != 0);
            }
            finally
            {
                foreach (var p in processes)
                {
                    p.Dispose();
                }
            }
        }
    }

    public void Launch() => Process.Start(new ProcessStartInfo(_exe) { UseShellExecute = true })?.Dispose();

    public async Task<CliResult> RunAsync(params string[] args)
    {
        var start = new ProcessStartInfo(_exe)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8,
        };
        foreach (var arg in args)
        {
            start.ArgumentList.Add(arg);
        }

        try
        {
            using var process = Process.Start(start)!;
            using var limit = new CancellationTokenSource(_timeout);
            try
            {
                var output = process.StandardOutput.ReadToEndAsync(limit.Token);
                var error = process.StandardError.ReadToEndAsync(limit.Token);
                await process.WaitForExitAsync(limit.Token);
                return new CliResult(process.ExitCode, await output + await error);
            }
            catch (OperationCanceledException)
            {
                process.Kill(entireProcessTree: true);
                return new CliResult(-1, $"herdr-app did not answer within {_timeout.TotalSeconds:0.#} s");
            }
        }
        catch (Exception e) when (e is Win32Exception or InvalidOperationException)
        {
            return new CliResult(-1, $"cannot run herdr-app: {e.Message}");
        }
    }
}

public static class HerdrStatus
{
    /// <summary>Overlays stay raw JSON: their shape is not documented, callers look for a quoted name.</summary>
    public static (string? Space, IReadOnlyList<string> Overlays) Parse(string json)
    {
        using var doc = JsonDocument.Parse(json);
        var space = doc.RootElement.TryGetProperty("space", out var s) && s.ValueKind == JsonValueKind.String ? s.GetString() : null;
        IReadOnlyList<string> overlays = doc.RootElement.TryGetProperty("overlays", out var o) && o.ValueKind == JsonValueKind.Array
            ? o.EnumerateArray().Select(x => x.GetRawText()).ToList()
            : [];
        return (space, overlays);
    }
}
