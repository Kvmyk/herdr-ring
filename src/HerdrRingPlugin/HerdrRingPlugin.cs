namespace Loupedeck.HerdrRingPlugin;

using HerdrRing.Core;

public class HerdrRingPlugin : Plugin
{
    private const string AgentBlockedEvent = "agentBlocked"; // also in package/events

    private HerdrClient? _client;
    private RingView? _logged;

    public override bool UsesApplicationApiOnly => true;

    public override bool HasNoApplication => true;

    internal HerdrState State { get; private set; } = null!;

    public override void Load()
    {
        this.PluginEvents.AddEvent(AgentBlockedEvent, "Agent blocked", "A Herdr agent has just stopped and waits for you");
        this._client = new HerdrClient();
        this.State = new HerdrState(this._client.GetAgentsAsync, new HerdrCli(), () => ModCatalog.Read(HerdrPaths.Mods, HerdrPaths.InstalledJson),
            new ProjectStore(Path.Combine(this.GetPluginDataDirectory(), "projects.json")))
        {
            OnError = e => this.Log.Error(e, "Reading Herdr failed"),
        };
        this.State.Changed += this.LogChange;
        this.State.AgentBlocked += this.Vibrate;
        this.State.Start();
    }

    public override void Unload()
    {
        this.State.Dispose();
        this._client?.Dispose();
    }

    private void Vibrate()
    {
        this.PluginEvents.RaiseEvent(AgentBlockedEvent);
        this.Log.Info("Haptic event raised");
    }

    private void LogChange()
    {
        var view = this.State.Now.View;
        if (view == this._logged)
        {
            return;
        }

        this._logged = view;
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
