namespace Loupedeck.HerdrRingPlugin;

using HerdrRing.Core;

public class HerdrRingPlugin : Plugin
{
    private const string AgentBlockedEvent = "agentBlocked"; // also in package/events

    public override bool UsesApplicationApiOnly => true;

    public override bool HasNoApplication => true;

    internal HerdrMonitor Monitor { get; } = new(new HerdrClient());

    public override void Load()
    {
        this.PluginEvents.AddEvent(AgentBlockedEvent, "Agent blocked", "A Herdr agent has just stopped and waits for you");
        this.Monitor.Changed += this.LogChange;
        this.Monitor.AgentBlocked += this.Vibrate;
        this.Monitor.Start();
    }

    public override void Unload() => this.Monitor.Dispose();

    private void Vibrate()
    {
        this.PluginEvents.RaiseEvent(AgentBlockedEvent);
        this.Log.Info("Haptic event raised");
    }

    private void LogChange(RingView view)
    {
        var delay = view.Target?.StatusSinceMs is { } since ? $", {DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() - since} ms after Herdr" : "";
        this.Log.Info($"View: {view.Text} {view.Label}{delay}");
    }
}

// Not tied to an application: the button works in any ring.
public class HerdrRingApplication : ClientApplication
{
    protected override string GetProcessName() => "";

    protected override string GetBundleName() => "";

    public override ClientApplicationStatus GetApplicationStatus() => ClientApplicationStatus.Unknown;
}
