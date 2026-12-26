using HerdrRing.Core;

namespace HerdrRing.Tests;

/// <summary>Stands in for the herdr-app program: records commands and answers from a script.</summary>
public sealed class FakeCli : IHerdrCli
{
    public bool IsInstalled { get; set; } = true;

    public bool IsRunning { get; set; } = true;

    public int Launches { get; private set; }

    public List<string> Calls { get; } = [];

    /// <summary>Answers a command line; null means success without output.</summary>
    public Func<string, CliResult?> Answer { get; set; } = _ => null;

    /// <summary>When set, commands wait for this answer.</summary>
    public Task<CliResult>? Pending { get; set; }

    public void Launch()
    {
        this.Launches++;
        this.IsRunning = true;
    }

    public Task<CliResult> RunAsync(params string[] args)
    {
        var line = string.Join(' ', args);
        this.Calls.Add(line);
        return this.Pending ?? Task.FromResult(this.Answer(line) ?? new CliResult(0, "{}"));
    }

    public static CliResult Ok(string text) => new(0, text);
}
