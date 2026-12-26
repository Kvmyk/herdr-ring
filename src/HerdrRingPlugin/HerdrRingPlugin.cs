namespace Loupedeck.HerdrRingPlugin;

public class HerdrRingPlugin : Plugin
{
    public override bool UsesApplicationApiOnly => true;

    public override bool HasNoApplication => true;

    public override void Load() => this.Log.Info("HerdrRing loaded");

    public override void Unload() => this.Log.Info("HerdrRing unloaded");
}

// Not tied to an application: the button works in any ring.
public class HerdrRingApplication : ClientApplication
{
    protected override string GetProcessName() => "";

    protected override string GetBundleName() => "";

    public override ClientApplicationStatus GetApplicationStatus() => ClientApplicationStatus.Unknown;
}
