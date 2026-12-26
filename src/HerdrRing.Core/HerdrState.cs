using System.Text.Json;

namespace HerdrRing.Core;

/// <summary>What the ring knows. Running means the window is open and Herdr answers.</summary>
public sealed record Snapshot(bool Running, IReadOnlyList<AgentInfo> Agents, IReadOnlyList<Project> Projects, IReadOnlyList<Mod> Mods)
{
    public RingView View { get; } = RingView.From(Agents, Running);

    /// <summary>The project shown now, or shown last before Herdr was closed.</summary>
    public Project? LastProject => this.Projects.Count > 0 ? this.Projects[0] : null;

    public bool Equals(Snapshot? other) => other is not null && this.Running == other.Running
        && this.Agents.SequenceEqual(other.Agents) && this.Projects.SequenceEqual(other.Projects) && this.Mods.SequenceEqual(other.Mods);

    public override int GetHashCode() => HashCode.Combine(this.Running, this.Agents.Count, this.Projects.Count, this.Mods.Count);
}

/// <summary>Reads Herdr every second, projects and mods every third time, and tells when something changed.</summary>
public sealed class HerdrState : IDisposable
{
    private const int AppEvery = 3;

    private readonly CancellationTokenSource _stop = new();
    private readonly BlockedDetector _blocked = new();
    private readonly Lock _gate = new();
    private readonly SemaphoreSlim _projects = new(1); // read, shown and saved by one caller at a time
    private readonly Func<CancellationToken, Task<IReadOnlyList<AgentInfo>>> _readAgents;
    private readonly IHerdrCli _cli;
    private readonly Func<IReadOnlyList<Mod>> _readMods;
    private readonly ProjectStore _store;
    private Snapshot _now;
    private int _polls;
    private bool _wasRunning;

    public HerdrState(Func<CancellationToken, Task<IReadOnlyList<AgentInfo>>> readAgents, IHerdrCli cli, Func<IReadOnlyList<Mod>> readMods, ProjectStore store)
    {
        _readAgents = readAgents;
        _cli = cli;
        _readMods = readMods;
        _store = store;
        _now = new Snapshot(false, [], store.Load(), []);
    }

    public event Action? Changed;

    /// <summary>An agent has just become blocked.</summary>
    public event Action? AgentBlocked;

    public Action<Exception>? OnError { get; set; }

    public Snapshot Now
    {
        get
        {
            lock (_gate)
            {
                return _now;
            }
        }
    }

    public void Start() => _ = Task.Run(async () =>
    {
        try
        {
            while (true)
            {
                await this.PollAsync(_stop.Token);
                await Task.Delay(TimeSpan.FromSeconds(1), _stop.Token);
            }
        }
        catch (OperationCanceledException)
        {
        }
    });

    public void Dispose() => _stop.Cancel();

    public async Task PollAsync(CancellationToken cancel = default)
    {
        try
        {
            IReadOnlyList<AgentInfo>? agents = null;
            var newBlock = false;
            try
            {
                agents = Sort(await _readAgents(cancel));
                newBlock = _blocked.HasNewBlock(agents);
            }
            catch (HerdrUnavailableException)
            {
                _blocked.Reset();
            }

            var running = _cli.IsRunning;
            var readApp = _polls++ % AppEvery == 0;
            var mods = readApp ? _readMods() : null;
            await _projects.WaitAsync(cancel);
            try
            {
                var projects = running && (readApp || !_wasRunning) ? await this.ReadProjectsAsync() : null;
                _wasRunning = running;
                this.Update(now => new Snapshot(running && agents is not null, agents ?? [], running ? projects ?? now.Projects : Project.Closed(now.Projects), mods ?? now.Mods));
                this.Save(projects);
            }
            finally
            {
                _projects.Release();
            }

            if (newBlock)
            {
                this.AgentBlocked?.Invoke();
            }
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            this.OnError?.Invoke(e);
        }
    }

    /// <summary>Reads the projects now, without waiting for the next poll.</summary>
    public async Task RefreshAppAsync()
    {
        await _projects.WaitAsync();
        try
        {
            if (await this.ReadProjectsAsync() is { } projects)
            {
                this.Update(now => now with { Projects = projects });
                this.Save(projects);
            }
        }
        finally
        {
            _projects.Release();
        }
    }

    /// <summary>Null when unknown: a window that is still loading answers with an error or an empty list.</summary>
    private async Task<IReadOnlyList<Project>?> ReadProjectsAsync()
    {
        var answer = await _cli.RunAsync("ls");
        try
        {
            return answer.Code == 0 && Project.ParseList(answer.Text) is { Count: > 0 } projects ? projects : null;
        }
        catch (Exception e) when (e is JsonException or InvalidOperationException)
        {
            return null;
        }
    }

    /// <summary>A click must not fail because the list could not be written.</summary>
    private void Save(IReadOnlyList<Project>? projects)
    {
        try
        {
            if (projects is not null)
            {
                _store.Save(projects);
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            this.OnError?.Invoke(e);
        }
    }

    private static List<AgentInfo> Sort(IReadOnlyList<AgentInfo> agents) => agents
        .OrderBy(a => a.Status switch { AgentStatus.Blocked or AgentStatus.Error => 0, AgentStatus.Working => 1, AgentStatus.Done => 2, _ => 3 })
        .ThenBy(a => a.StatusSinceMs ?? long.MaxValue)
        .ToList();

    private void Update(Func<Snapshot, Snapshot> change)
    {
        lock (_gate)
        {
            var next = change(_now);
            // `with` copies the computed view, so it is always built anew.
            next = new Snapshot(next.Running, next.Agents, next.Projects, next.Mods);
            if (next.Equals(_now))
            {
                return;
            }

            _now = next;
        }

        this.Changed?.Invoke();
    }
}
