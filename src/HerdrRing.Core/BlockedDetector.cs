namespace HerdrRing.Core;

/// <summary>Finds agents that have just become blocked. The first list after start or Reset is only a baseline.</summary>
public sealed class BlockedDetector
{
    private HashSet<(string Terminal, long? Since)>? _known;

    /// <summary>Call when Herdr is offline, so reconnecting does not report old blocks as new.</summary>
    public void Reset() => _known = null;

    public bool HasNewBlock(IReadOnlyList<AgentInfo> agents)
    {
        // The time is part of the key: it catches blocked -> working -> blocked between two polls.
        var blocked = agents.Where(a => a.Status == AgentStatus.Blocked).Select(a => (a.Terminal, a.StatusSinceMs)).ToHashSet();
        var isNew = _known is not null && !blocked.IsSubsetOf(_known);
        _known = blocked;
        return isNew;
    }
}
