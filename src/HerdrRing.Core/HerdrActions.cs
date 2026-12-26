using System.Text.Json;

namespace HerdrRing.Core;

public enum ActionPhase { Idle, Starting, Running, Failed }

/// <summary>How a button's action goes. Code and Detail are set after a failure.</summary>
public sealed record ActionStatus(ActionPhase Phase, string? Code = null, string? Detail = null)
{
    public static readonly ActionStatus Idle = new(ActionPhase.Idle);
}

/// <summary>Code picks the text for the user: notInstalled, startTimeout, modMissing, projectMissing or commandFailed.</summary>
public sealed class HerdrActionException(string code, string detail = "") : Exception($"{code}: {detail}")
{
    public string Code { get; } = code;

    public string Detail { get; } = detail;
}

/// <summary>Everything a click can do. Each action starts Herdr first when it is closed.</summary>
public sealed class HerdrActions(
    IHerdrCli cli, HerdrState state, Func<Task> raiseWindow, string modsFolder, TimeSpan? step = null, TimeProvider? time = null)
{
    private static readonly TimeSpan StartLimit = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan CommandLimit = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan EmptyLimit = TimeSpan.FromSeconds(3);
    private static readonly TimeSpan FailureShown = TimeSpan.FromSeconds(3);

    private readonly TimeSpan _step = step ?? TimeSpan.FromMilliseconds(150);
    private readonly TimeProvider _time = time ?? TimeProvider.System;
    private readonly Lock _gate = new();
    private (string Key, ActionStatus Status) _current = ("", ActionStatus.Idle);
    private ITimer? _clear;
    private int _busy;

    /// <summary>A button's status changed.</summary>
    public event Action? Changed;

    /// <summary>One line per finished action, for the log.</summary>
    public Action<string>? Log { get; set; }

    public ActionStatus StatusOf(string key)
    {
        lock (_gate)
        {
            return _current.Key == key ? _current.Status : ActionStatus.Idle;
        }
    }

    /// <summary>Runs one action at a time; clicks in the meantime are ignored. Never throws.</summary>
    public async Task Run(string key, Func<Task> action)
    {
        if (Interlocked.Exchange(ref _busy, 1) == 1)
        {
            this.Log?.Invoke($"{key}: ignored, another action is running");
            return;
        }

        var started = _time.GetTimestamp();
        try
        {
            this.Show(key, new ActionStatus(ActionPhase.Running));
            await action();
            this.Log?.Invoke($"{key}: done in {_time.GetElapsedTime(started).TotalMilliseconds:0} ms");
            this.Show(key, ActionStatus.Idle);
        }
        catch (Exception e)
        {
            this.Log?.Invoke($"{key}: failed after {_time.GetElapsedTime(started).TotalMilliseconds:0} ms, {e.Message}");
            var failure = e as HerdrActionException ?? new HerdrActionException("commandFailed", e.Message);
            this.Show(key, new ActionStatus(ActionPhase.Failed, failure.Code, failure.Detail));
        }
        finally
        {
            _busy = 0;
        }
    }

    public Task ShowAsync() => this.EnsureOpenAsync();

    public async Task OpenAgentAsync(string terminal)
    {
        await this.EnsureOpenAsync();
        await this.DoAsync("agent.focus", "--terminal", terminal);
    }

    public async Task OpenProjectAsync(Project project)
    {
        if (!project.IsOpen && !this.IsKnownOpen(project.Folder) && !Directory.Exists(project.Folder))
        {
            throw new HerdrActionException("projectMissing", project.ShortName);
        }

        await this.EnsureOpenAsync();
        await this.SelectAsync(project);
    }

    /// <summary>Opens a mod in the given folder, or in the project used last.</summary>
    public async Task OpenModAsync(string mod, string? folder = null)
    {
        if (!ModCatalog.IsSafeName(mod) || !Directory.Exists(Path.Combine(modsFolder, mod)))
        {
            throw new HerdrActionException("modMissing", mod);
        }

        var known = state.Now.Projects;
        var project = folder is null ? null : known.FirstOrDefault(p => Project.SameFolder(p.Folder, folder)) ?? new Project(null, folder, folder);
        if (project is { IsOpen: false } && !Directory.Exists(project.Folder))
        {
            throw new HerdrActionException("projectMissing", project.ShortName);
        }

        var started = await this.EnsureOpenAsync();
        if (project is null && started && known.Count > 0 && (this.IsKnownOpen(known[0].Folder) || Directory.Exists(known[0].Folder)))
        {
            project = known[0];
        }

        if (project is not null)
        {
            await this.SelectAsync(project);
        }

        // mod.open and app.palette close what is already open, so look first.
        if (!await this.IsOverlayOpenAsync($"\"{mod}\""))
        {
            await this.DoAsync("mod.open", "--name", mod);
        }
    }

    public async Task NewAgentAsync(string command)
    {
        await this.EnsureOpenAsync();
        await this.DoAsync("tab.new", "--name", command, "--argv", JsonSerializer.Serialize(new[] { command }));
    }

    public async Task NewTerminalAsync()
    {
        await this.EnsureOpenAsync();
        await this.DoAsync("tab.new");
    }

    public async Task OpenPaletteAsync()
    {
        await this.EnsureOpenAsync();
        if (!await this.IsOverlayOpenAsync("palette"))
        {
            await this.DoAsync("app.palette");
        }
    }

    /// <summary>Returns true when Herdr had to be started.</summary>
    private async Task<bool> EnsureOpenAsync()
    {
        if (cli.IsRunning)
        {
            await raiseWindow();
            return false;
        }

        if (!cli.IsInstalled)
        {
            throw new HerdrActionException("notInstalled");
        }

        this.Starting();
        cli.Launch();
        var limit = _time.GetUtcNow() + StartLimit;
        DateTimeOffset? answeredAt = null;
        while (true)
        {
            var now = _time.GetUtcNow();
            if (await cli.RunAsync("ls") is { Code: 0 } answer)
            {
                // An open window knows recent projects first and open ones a moment later; there may be none at all.
                answeredAt ??= now;
                if (Projects(answer.Text).Any(p => p.IsOpen) || now - answeredAt >= EmptyLimit)
                {
                    break;
                }
            }

            if (now > limit)
            {
                throw new HerdrActionException("startTimeout");
            }

            await Task.Delay(_step);
        }

        await state.RefreshAppAsync();
        return true;
    }

    private async Task SelectAsync(Project project)
    {
        var open = state.Now.Projects.Where(p => p.IsOpen && Project.SameFolder(p.Folder, project.Folder)).ToList();
        var id = (open.FirstOrDefault(p => p.Id == project.Id) ?? open.FirstOrDefault())?.Id;
        if (id is not null)
        {
            await this.DoAsync("space.select", "--id", id);
            await this.WaitAsync(async () => HerdrStatus.Parse((await this.AskAsync("status")).Text).Space == id);
        }
        else
        {
            await this.DoAsync("space.new", "--name", project.ShortName, "--folder", project.Folder);
            await this.WaitAsync(async () => Projects((await this.AskAsync("ls")).Text).Any(p => p.Active && Project.SameFolder(p.Folder, project.Folder)));
        }

        await state.RefreshAppAsync();
    }

    private bool IsKnownOpen(string folder) => state.Now.Projects.Any(p => p.IsOpen && Project.SameFolder(p.Folder, folder));

    private async Task<bool> IsOverlayOpenAsync(string text) =>
        HerdrStatus.Parse((await this.AskAsync("status")).Text).Overlays.Any(o => o.Contains(text, StringComparison.Ordinal));

    private static IReadOnlyList<Project> Projects(string ls)
    {
        try
        {
            return Project.ParseList(ls);
        }
        catch (JsonException)
        {
            return [];
        }
    }

    private async Task WaitAsync(Func<Task<bool>> done)
    {
        var limit = _time.GetUtcNow() + CommandLimit;
        while (!await done())
        {
            if (_time.GetUtcNow() > limit)
            {
                throw new HerdrActionException("commandFailed", "project did not open");
            }

            await Task.Delay(_step);
        }
    }

    private Task DoAsync(params string[] args) => this.AskAsync(["do", .. args]);

    private async Task<CliResult> AskAsync(params string[] args)
    {
        var result = await cli.RunAsync(args);
        return result.Code == 0
            ? result
            : throw new HerdrActionException("commandFailed", result.Text.Split('\n').Select(l => l.Trim()).FirstOrDefault(l => l.Length > 0) ?? $"exit {result.Code}");
    }

    private void Starting()
    {
        string key;
        lock (_gate)
        {
            key = _current.Key;
        }

        this.Show(key, new ActionStatus(ActionPhase.Starting));
    }

    private void Show(string key, ActionStatus status)
    {
        lock (_gate)
        {
            _clear?.Dispose();
            _clear = null;
            _current = (key, status);
            if (status.Phase == ActionPhase.Failed)
            {
                _clear = _time.CreateTimer(_ => this.Clear(status), null, FailureShown, Timeout.InfiniteTimeSpan);
            }
        }

        this.Changed?.Invoke();
    }

    private void Clear(ActionStatus failure)
    {
        lock (_gate)
        {
            if (!ReferenceEquals(_current.Status, failure))
            {
                return; // another action has started meanwhile
            }

            _current = ("", ActionStatus.Idle);
        }

        this.Changed?.Invoke();
    }
}
