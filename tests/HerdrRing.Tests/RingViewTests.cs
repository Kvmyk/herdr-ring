using HerdrRing.Core;

namespace HerdrRing.Tests;

public class RingViewTests
{
    private static AgentInfo Agent(string id, AgentStatus status, long? since = 1) => new(id, "claude-code", status, since, "");

    [Fact]
    public void Waiting_wins_and_targets_the_longest_wait()
    {
        var view = RingView.From([Agent("t1", AgentStatus.Working), Agent("t2", AgentStatus.Blocked, 200), Agent("t3", AgentStatus.Blocked, 100), Agent("t4", AgentStatus.Blocked, null)], running: true);
        Assert.Equal((RingState.Waiting, 3, "t3"), (view.State, view.Count, view.Target?.Terminal));
    }

    [Fact]
    public void Error_needs_the_user_too() => Assert.Equal(RingState.Waiting, RingView.From([Agent("t1", AgentStatus.Error)], running: true).State);

    [Fact]
    public void Working_shows_a_count_and_has_no_target()
    {
        var view = RingView.From([Agent("t1", AgentStatus.Working), Agent("t2", AgentStatus.Working), Agent("t3", AgentStatus.Idle)], running: true);
        Assert.Equal(new RingView(RingState.Working, 2), view);
    }

    [Fact]
    public void Done_idle_or_no_agents_is_clear()
    {
        Assert.Equal(RingState.Clear, RingView.From([Agent("t1", AgentStatus.Done), Agent("t2", AgentStatus.Idle)], running: true).State);
        Assert.Equal(RingState.Clear, RingView.From([], running: true).State);
    }

    [Fact]
    public void Same_situation_gives_an_equal_view() => // so the icon is not redrawn
        Assert.Equal(RingView.From([Agent("t1", AgentStatus.Blocked)], running: true), RingView.From([Agent("t1", AgentStatus.Blocked)], running: true));

    [Fact]
    public void Closed_window_still_shows_who_waits() // agents outlive the window
    {
        Assert.Equal(RingState.Waiting, RingView.From([Agent("t1", AgentStatus.Blocked)], running: false).State);
        Assert.Equal(RingState.Offline, RingView.From([Agent("t1", AgentStatus.Working)], running: false).State);
        Assert.Equal(RingState.Offline, RingView.From([], running: false).State);
    }
}
