using HerdrRing.Core;

namespace HerdrRing.Tests;

public class BlockedDetectorTests
{
    private static AgentInfo[] One(AgentStatus status, long since) => [new("t1", "claude-code", status, since, "")];

    [Fact]
    public void One_block_is_reported_once()
    {
        var detector = new BlockedDetector();
        Assert.False(detector.HasNewBlock(One(AgentStatus.Working, 1)));
        Assert.True(detector.HasNewBlock(One(AgentStatus.Blocked, 2)));
        Assert.False(detector.HasNewBlock(One(AgentStatus.Blocked, 2)));
        Assert.False(detector.HasNewBlock(One(AgentStatus.Working, 3)));
        Assert.True(detector.HasNewBlock(One(AgentStatus.Blocked, 4)));
    }

    [Fact]
    public void Quick_unblock_and_block_between_polls_is_reported()
    {
        var detector = new BlockedDetector();
        detector.HasNewBlock(One(AgentStatus.Blocked, 1));
        Assert.True(detector.HasNewBlock(One(AgentStatus.Blocked, 5)));
    }

    [Fact]
    public void Start_and_reconnect_are_silent()
    {
        var detector = new BlockedDetector();
        Assert.False(detector.HasNewBlock(One(AgentStatus.Blocked, 1)));
        detector.Reset();
        Assert.False(detector.HasNewBlock(One(AgentStatus.Blocked, 9)));
    }

    [Fact]
    public void Error_does_not_vibrate()
    {
        var detector = new BlockedDetector();
        detector.HasNewBlock(One(AgentStatus.Working, 1));
        Assert.False(detector.HasNewBlock(One(AgentStatus.Error, 2)));
    }
}
