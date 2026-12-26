namespace HerdrRing.Core;

public enum RingState { Offline, Clear, Working, Waiting }

/// <summary>What the button shows. Target is the agent a click opens, if any.</summary>
public sealed record RingView(RingState State, int Count = 0, AgentInfo? Target = null)
{
    public static readonly RingView Offline = new(RingState.Offline);

    /// <summary>Error counts as waiting: like a blocked agent, it will not go on without the user. Agents outlive the window, so a waiting one shows even when Herdr is closed.</summary>
    public static RingView From(IReadOnlyList<AgentInfo> agents, bool running)
    {
        var waiting = agents.Where(a => a.Status is AgentStatus.Blocked or AgentStatus.Error).ToList();
        if (waiting.Count > 0)
        {
            return new RingView(RingState.Waiting, waiting.Count, waiting.MinBy(a => a.StatusSinceMs ?? long.MaxValue));
        }

        if (!running)
        {
            return Offline;
        }

        var working = agents.Count(a => a.Status == AgentStatus.Working);
        return working > 0 ? new RingView(RingState.Working, working) : new RingView(RingState.Clear);
    }

    public string Text => this.State is RingState.Waiting or RingState.Working ? this.Count.ToString() : this.State == RingState.Clear ? "OK" : "–";

    public string Label => this.State switch
    {
        RingState.Waiting => "waiting",
        RingState.Working => "working",
        RingState.Clear => "clear",
        _ => "offline",
    };
}
