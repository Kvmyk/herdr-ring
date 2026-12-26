using HerdrRing.Core;
using Microsoft.Extensions.Time.Testing;

namespace HerdrRing.Tests;

public sealed class HerdrActionsTests : IDisposable
{
    private readonly TempFolder _temp = new();
    private readonly FakeCli _cli = new();
    private readonly FakeTimeProvider _time = new();
    private readonly HerdrState _state;
    private readonly HerdrActions _actions;
    private string _space = "sp1";
    private string _overlays = "[]";
    private int _failingLs;
    private int _raised;

    public HerdrActionsTests()
    {
        Directory.CreateDirectory(this.Folder("b"));
        Directory.CreateDirectory(this.Folder("c"));
        foreach (var mod in new[] { "notes", "changes" })
        {
            Directory.CreateDirectory(Path.Combine(_temp.Root, "mods", mod));
        }

        _cli.Answer = this.Herdr;
        _state = new HerdrState(_ => Task.FromResult<IReadOnlyList<AgentInfo>>([]), _cli, () => [], new ProjectStore(Path.Combine(_temp.Root, "projects.json")));
        _actions = new HerdrActions(_cli, _state, () => { _raised++; return Task.CompletedTask; }, Path.Combine(_temp.Root, "mods"), TimeSpan.FromMilliseconds(1), _time);
    }

    public void Dispose()
    {
        _state.Dispose();
        _temp.Dispose();
    }

    [Fact]
    public async Task Running_herdr_is_raised_not_launched()
    {
        await _actions.ShowAsync();
        Assert.Equal((1, 0), (_raised, _cli.Launches));
    }

    [Fact]
    public async Task Closed_herdr_is_launched_and_waited_for()
    {
        _cli.IsRunning = false;
        _failingLs = 2;
        await _actions.OpenAgentAsync("t7");
        Assert.Equal(1, _cli.Launches);
        Assert.Equal("do agent.focus --terminal t7", _cli.Calls[^1]);
        Assert.True(_cli.Calls.Count(c => c == "ls") >= 3);
    }

    [Fact]
    public async Task Start_gives_up_after_30_seconds()
    {
        _cli.IsRunning = false;
        _failingLs = int.MaxValue;
        _time.AutoAdvanceAmount = TimeSpan.FromSeconds(1);
        var error = await Assert.ThrowsAsync<HerdrActionException>(_actions.ShowAsync);
        Assert.Equal("startTimeout", error.Code);
        Assert.InRange(_cli.Calls.Count, 20, 40);
    }

    [Fact]
    public async Task First_start_without_any_projects_does_not_hang()
    {
        _cli.IsRunning = false;
        _cli.Answer = line => line == "ls" ? FakeCli.Ok("""{"spaces":[],"recent":[]}""") : null;
        _time.AutoAdvanceAmount = TimeSpan.FromSeconds(1);
        await _actions.ShowAsync();
        Assert.Equal(1, _cli.Launches);
    }

    [Fact]
    public async Task Start_waits_for_open_projects_not_only_recent_ones() // recent ones are known earlier
    {
        _cli.IsRunning = false;
        var early = 2;
        _cli.Answer = line => line == "ls" && early-- > 0
            ? FakeCli.Ok(System.Text.Json.JsonSerializer.Serialize(new { spaces = Array.Empty<object>(), recent = new[] { new { name = "b", folder = this.Folder("b") } } }))
            : this.Herdr(line);
        await _actions.OpenModAsync("notes", this.Folder("b")).WaitAsync(TimeSpan.FromSeconds(5));
        Assert.Contains("do space.select --id sp2", _cli.Calls);
        Assert.DoesNotContain(_cli.Calls, c => c.StartsWith("do space.new"));
    }

    [Fact]
    public async Task Of_two_open_projects_in_one_folder_the_clicked_one_is_selected()
    {
        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        _cli.Answer = line => line == "ls" ? FakeCli.Ok("""{"spaces":[{"id":"sp1","name":"x","folder":""},{"id":"sp2","name":"y","folder":""}]}""") : this.Herdr(line);
        await _state.PollAsync();
        await _actions.OpenProjectAsync(new Project("sp2", "y", home)).WaitAsync(TimeSpan.FromSeconds(5));
        Assert.Contains("do space.select --id sp2", _cli.Calls);
    }

    [Fact]
    public async Task Projects_that_cannot_be_saved_do_not_stop_a_mod()
    {
        Directory.CreateDirectory(Path.Combine(_temp.Root, "projects.json"));
        _cli.IsRunning = false;
        await _actions.OpenModAsync("notes");
        Assert.Equal("do mod.open --name notes", _cli.Calls[^1]);
    }

    [Fact]
    public async Task Missing_herdr_says_so()
    {
        _cli.IsRunning = false;
        _cli.IsInstalled = false;
        Assert.Equal("notInstalled", (await Assert.ThrowsAsync<HerdrActionException>(_actions.ShowAsync)).Code);
        Assert.Equal(0, _cli.Launches);
    }

    [Fact]
    public async Task Open_project_is_selected()
    {
        await _state.PollAsync();
        await _actions.OpenProjectAsync(new Project("stale", "b", this.Folder("b")));
        Assert.Contains("do space.select --id sp2", _cli.Calls);
    }

    [Fact]
    public async Task Recent_project_is_opened_under_its_short_name()
    {
        await _state.PollAsync();
        await _actions.OpenProjectAsync(new Project(null, this.Folder("c"), this.Folder("c")));
        Assert.Contains($"do space.new --name c --folder {this.Folder("c")}", _cli.Calls);
    }

    [Fact]
    public async Task Missing_folder_fails_with_projectMissing()
    {
        var error = await Assert.ThrowsAsync<HerdrActionException>(() => _actions.OpenProjectAsync(new Project(null, "gone", this.Folder("gone"))));
        Assert.Equal(("projectMissing", "gone"), (error.Code, error.Detail));
    }

    [Fact]
    public async Task Mod_in_a_folder_selects_the_project_first()
    {
        await _state.PollAsync();
        _cli.Calls.Clear();
        await _actions.OpenModAsync("notes", this.Folder("b"));
        Assert.Equal(["do space.select --id sp2", "status", "status", "do mod.open --name notes"], _cli.Calls.Where(c => c != "ls"));
    }

    [Fact]
    public async Task Mod_without_a_folder_stays_in_the_shown_project()
    {
        await _state.PollAsync();
        await _actions.OpenModAsync("notes");
        Assert.DoesNotContain(_cli.Calls, c => c.Contains("space."));
        Assert.Equal("do mod.open --name notes", _cli.Calls[^1]);
    }

    [Fact]
    public async Task Mod_after_a_start_goes_to_the_project_used_last()
    {
        await _state.PollAsync();
        _space = "sp2";
        await _state.RefreshAppAsync();
        _cli.IsRunning = false;
        await _state.PollAsync();
        _space = "sp1"; // Herdr comes back with another project
        await _actions.OpenModAsync("notes");
        Assert.Contains("do space.select --id sp2", _cli.Calls);
        Assert.Equal("do mod.open --name notes", _cli.Calls[^1]);
    }

    [Fact]
    public async Task Open_mod_is_left_open() // mod.open on an open mod closes it
    {
        _overlays = """[{"mod":"notes"}]""";
        await _actions.OpenModAsync("notes");
        Assert.DoesNotContain(_cli.Calls, c => c.Contains("mod.open"));
    }

    [Fact]
    public async Task Another_mod_with_a_longer_name_does_not_count_as_open()
    {
        _overlays = """[{"mod":"notes-extra"}]""";
        await _actions.OpenModAsync("notes");
        Assert.Contains("do mod.open --name notes", _cli.Calls);
    }

    [Theory]
    [InlineData("removed")]
    [InlineData("..")]
    [InlineData("")]
    public async Task Removed_mod_fails_without_starting_herdr(string mod)
    {
        _cli.IsRunning = false;
        var error = await Assert.ThrowsAsync<HerdrActionException>(() => _actions.OpenModAsync(mod));
        Assert.Equal("modMissing", error.Code);
        Assert.Equal(0, _cli.Launches);
    }

    [Fact]
    public async Task Agents_terminals_and_the_palette_use_their_commands()
    {
        await _actions.NewAgentAsync("claude");
        await _actions.NewTerminalAsync();
        await _actions.OpenPaletteAsync();
        Assert.Equal(["do tab.new --name claude --argv [\"claude\"]", "do tab.new", "status", "do app.palette"], _cli.Calls);

        _cli.Calls.Clear();
        _overlays = "[\"palette\"]";
        await _actions.OpenPaletteAsync();
        Assert.Equal(["status"], _cli.Calls);
    }

    [Fact]
    public async Task Refused_command_carries_the_first_line_of_the_answer()
    {
        _cli.Answer = _ => new CliResult(1, "\nno such pane\nhelp: ...");
        var error = await Assert.ThrowsAsync<HerdrActionException>(_actions.NewTerminalAsync);
        Assert.Equal(("commandFailed", "no such pane"), (error.Code, error.Detail));
    }

    [Fact]
    public async Task Second_click_while_busy_is_ignored()
    {
        var gate = new TaskCompletionSource();
        var runs = 0;
        var first = _actions.Run("a", () => { runs++; return gate.Task; });
        await _actions.Run("a", () => { runs++; return Task.CompletedTask; });
        await _actions.Run("b", () => { runs++; return Task.CompletedTask; });
        Assert.Equal(ActionPhase.Running, _actions.StatusOf("a").Phase);
        gate.SetResult();
        await first;
        Assert.Equal(1, runs);
        Assert.Equal(ActionPhase.Idle, _actions.StatusOf("a").Phase);
    }

    [Fact]
    public async Task Failure_shows_for_3_seconds_on_its_own_button()
    {
        var changes = 0;
        _actions.Changed += () => Interlocked.Increment(ref changes);
        await _actions.Run("a", () => throw new HerdrActionException("modMissing", "notes"));
        Assert.Equal(new ActionStatus(ActionPhase.Failed, "modMissing", "notes"), _actions.StatusOf("a"));
        Assert.Equal(ActionPhase.Idle, _actions.StatusOf("b").Phase);

        var before = changes;
        _time.Advance(TimeSpan.FromSeconds(3));
        Assert.Equal(ActionPhase.Idle, _actions.StatusOf("a").Phase);
        Assert.True(changes > before); // so the button is drawn again
    }

    [Fact]
    public async Task Unexpected_errors_show_as_a_failure_too()
    {
        await _actions.Run("a", () => throw new InvalidOperationException("boom"));
        Assert.Equal(new ActionStatus(ActionPhase.Failed, "commandFailed", "boom"), _actions.StatusOf("a"));
    }

    [Fact]
    public async Task Button_shows_that_herdr_is_starting()
    {
        _cli.IsRunning = false;
        var phases = new List<ActionPhase>();
        _actions.Changed += () => phases.Add(_actions.StatusOf("a").Phase);
        await _actions.Run("a", _actions.ShowAsync);
        Assert.Equal([ActionPhase.Running, ActionPhase.Starting, ActionPhase.Idle], phases);
    }

    private string Folder(string name) => Path.Combine(_temp.Root, name);

    /// <summary>A small Herdr: two open projects (sp1 in a, sp2 in b), selecting and opening works.</summary>
    private CliResult? Herdr(string line)
    {
        if (line == "ls")
        {
            if (_failingLs > 0)
            {
                _failingLs--;
                return new CliResult(1, "no window");
            }

            var spaces = new[] { ("sp1", "a"), ("sp2", "b") }.Concat(_space == "sp3" ? [("sp3", "c")] : [])
                .Select(s => new { id = s.Item1, name = s.Item2, folder = this.Folder(s.Item2), machine = (string?)null, active = s.Item1 == _space });
            return FakeCli.Ok(System.Text.Json.JsonSerializer.Serialize(new { spaces, recent = Array.Empty<object>() }));
        }

        if (line == "status")
        {
            return FakeCli.Ok($$"""{"space":"{{_space}}","overlays":{{_overlays}}}""");
        }

        if (line.StartsWith("do space.select --id "))
        {
            _space = line["do space.select --id ".Length..];
        }
        else if (line.StartsWith("do space.new"))
        {
            _space = "sp3";
        }

        return null;
    }
}
