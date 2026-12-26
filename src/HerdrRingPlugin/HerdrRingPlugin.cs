[assembly: System.Runtime.Versioning.SupportedOSPlatform("windows")]

namespace Loupedeck.HerdrRingPlugin;

using HerdrRing.Core;

public class HerdrRingPlugin : Plugin
{
    private const string AgentBlockedEvent = "agentBlocked"; // also in package/events

    private readonly HerdrClient _client = new();
    private readonly Lazy<HerdrState> _state;
    private readonly Lazy<HerdrActions> _actions;
    private RingView? _logged;

    public HerdrRingPlugin()
    {
        // Built on first use: buttons load before Load() runs, and the data folder is not known in the constructor.
        this._state = new(() => new HerdrState(
            this._client.GetAgentsAsync,
            this.Cli,
            () => ModCatalog.Read(HerdrPaths.Mods, HerdrPaths.InstalledJson),
            new ProjectStore(Path.Combine(this.GetPluginDataDirectory(), "projects.json")))
        {
            OnError = e => this.Log.Error(e, "Reading Herdr failed"),
        });
        this._actions = new(() => new HerdrActions(this.Cli, this.State, this.RaiseWindowAsync, HerdrPaths.Mods)
        {
            Log = line => this.Log.Info(line),
        });
    }

    public override bool UsesApplicationApiOnly => true;

    public override bool HasNoApplication => false;

    internal IHerdrCli Cli { get; } = new HerdrCli();

    internal HerdrState State => this._state.Value;

    internal HerdrActions Actions => this._actions.Value;

    public override void Load()
    {
        this.PluginEvents.AddEvent(AgentBlockedEvent, "Agent blocked", "A Herdr agent has just stopped and waits for you");
        this.State.Changed += this.LogChange;
        this.State.AgentBlocked += this.Vibrate;
        this.State.Start();
    }

    public override void Unload()
    {
        this.State.Dispose();
        this._client.Dispose();
    }

    private async Task RaiseWindowAsync() => this.Log.Info($"Window: {await HerdrWindow.RaiseAsync()}");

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

/// <summary>Ties the plugin to the Herdr window, so that Herdr gets a ring of its own.</summary>
public class HerdrRingApplication : ClientApplication
{
    protected override string GetProcessName() => "herdr-app";

    protected override string GetBundleName() => "";

    public override ClientApplicationStatus GetApplicationStatus() => ClientApplicationStatus.Installed;
}
