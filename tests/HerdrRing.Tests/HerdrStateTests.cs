using HerdrRing.Core;

namespace HerdrRing.Tests;

public sealed class HerdrStateTests : IDisposable
{
    private const string Ls = """{"spaces":[{"id":"sp1","name":"b","folder":"C:\b","machine":null,"active":true}],"recent":[]}""";

    private readonly TempFolder _temp = new();
    private readonly FakeCli _cli = new() { Answer = line => line == "ls" ? FakeCli.Ok(Ls) : null };
    private readonly ProjectStore _store;
    private IReadOnlyList<AgentInfo> _agents = [];
    private bool _coreIsDown;

    public HerdrStateTests() => _store = new ProjectStore(Path.Combine(_temp.Root, "projects.json"));

    public void Dispose() => _temp.Dispose();

    [Fact]
    public async Task Agents_who_need_the_user_come_first()
    {
        _agents = [Agent("t1", AgentStatus.Idle), Agent("t2", AgentStatus.Error, 200), Agent("t3", AgentStatus.Blocked, 100), Agent("t4", AgentStatus.Working), Agent("t5", AgentStatus.Done)];
        using var state = this.Create();
        await state.PollAsync();
        Assert.Equal(["t3", "t2", "t4", "t5", "t1"], state.Now.Agents.Select(a => a.Terminal));
    }

    [Fact]
    public async Task Closed_herdr_is_not_asked_and_saved_projects_are_used()
    {
        _store.Save([new(null, "saved", _temp.Root)]);
        _cli.IsRunning = false;
        using var state = this.Create();
        await state.PollAsync();
        Assert.Empty(_cli.Calls);
        Assert.Equal("saved", state.Now.LastProject?.Name);
        Assert.Equal(RingState.Offline, state.Now.View.State);
    }

    [Fact]
    public async Task Closing_the_window_marks_projects_closed_and_reopening_reads_them_at_once()
    {
        using var state = this.Create();
        await state.PollAsync();
        Assert.Equal("sp1", state.Now.LastProject?.Id);

        _cli.IsRunning = false;
        await state.PollAsync();
        Assert.Equal((null, "b"), (state.Now.LastProject?.Id, state.Now.LastProject?.Name));

        _cli.IsRunning = true;
        await state.PollAsync();
        Assert.Equal("sp1", state.Now.LastProject?.Id);
    }

    [Fact]
    public async Task Failed_or_empty_answer_keeps_the_known_projects()
    {
        using var state = this.Create();
        await state.PollAsync();
        _cli.Answer = _ => new CliResult(1, "not ready");
        await state.RefreshAppAsync();
        _cli.Answer = _ => FakeCli.Ok("""{"spaces":[],"recent":[]}"""); // the window answers before it has loaded its spaces
        await state.RefreshAppAsync();
        _cli.Answer = _ => FakeCli.Ok("not json");
        await state.RefreshAppAsync();
        Assert.Equal("b", state.Now.LastProject?.Name);
    }

    [Fact]
    public async Task Projects_that_cannot_be_saved_are_reported_but_still_used()
    {
        Directory.CreateDirectory(Path.Combine(_temp.Root, "projects.json")); // a folder where the file should be
        using var state = this.Create();
        var errors = new List<Exception>();
        state.OnError = errors.Add;
        await state.RefreshAppAsync();
        Assert.Equal("sp1", state.Now.LastProject?.Id);
        Assert.Single(errors);
    }

    [Fact]
    public async Task Projects_are_read_one_at_a_time() // so an older list never replaces a newer one
    {
        using var state = this.Create();
        var first = new TaskCompletionSource<CliResult>();
        _cli.Pending = first.Task;
        var poll = state.PollAsync();
        _cli.Pending = null;
        var refresh = state.RefreshAppAsync();
        Assert.Equal(1, _cli.Calls.Count(c => c == "ls"));
        first.SetResult(FakeCli.Ok(Ls.Replace("sp1", "old")));
        await Task.WhenAll(poll, refresh);
        Assert.Equal("sp1", state.Now.LastProject?.Id);
    }

    [Fact]
    public async Task Same_data_is_reported_once()
    {
        _agents = [Agent("t1", AgentStatus.Working)];
        using var state = this.Create();
        var changes = 0;
        state.Changed += () => changes++;
        await state.PollAsync();
        await state.PollAsync();
        Assert.Equal(1, changes);
    }

    [Fact]
    public async Task Agents_that_come_back_after_a_lost_connection_are_not_new_blocks()
    {
        _agents = [Agent("t1", AgentStatus.Blocked, 1)];
        using var state = this.Create();
        var blocked = 0;
        state.AgentBlocked += () => blocked++;
        await state.PollAsync();
        _coreIsDown = true;
        await state.PollAsync();
        Assert.Empty(state.Now.Agents);
        Assert.Equal(RingState.Offline, state.Now.View.State);
        _coreIsDown = false;
        await state.PollAsync();
        Assert.Equal(0, blocked);

        _agents = [Agent("t1", AgentStatus.Blocked, 1), Agent("t2", AgentStatus.Blocked, 2)];
        await state.PollAsync();
        Assert.Equal(1, blocked);
    }

    [Fact]
    public async Task Projects_are_read_on_every_third_poll()
    {
        using var state = this.Create();
        for (var i = 0; i < 7; i++)
        {
            await state.PollAsync();
        }

        Assert.Equal(3, _cli.Calls.Count(c => c == "ls"));
    }

    [Fact]
    public async Task A_failing_listener_does_not_stop_the_polling()
    {
        using var state = this.Create();
        var errors = new List<Exception>();
        state.OnError = errors.Add;
        state.Changed += () => throw new InvalidOperationException("listener");
        await state.PollAsync();
        Assert.Equal("listener", Assert.Single(errors).Message);
    }

    private static AgentInfo Agent(string id, AgentStatus status, long? since = 1) => new(id, "claude-code", status, since, "");

    private HerdrState Create() => new(
        _ => _coreIsDown ? throw new HerdrUnavailableException("down") : Task.FromResult(_agents), _cli, () => [], _store);
}
