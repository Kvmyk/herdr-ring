namespace HerdrRing.Core;

public enum AgentStatus { Unknown, Idle, Done, Working, Blocked, Error }

/// <summary>One agent. StatusSinceMs is when its status word last changed (Unix ms), if Herdr said.</summary>
public sealed record AgentInfo(string Terminal, string App, AgentStatus Status, long? StatusSinceMs, string Where);
