namespace Loupedeck.HerdrRingPlugin;

using HerdrRing.Core;

/// <summary>A button's picture and the name shown next to the pointer.</summary>
public sealed record ButtonLook(string Svg, string Label)
{
    /// <summary>A starting or failed action replaces the usual look.</summary>
    public static ButtonLook For(ActionStatus status, Func<ButtonLook> usual) => status.Phase switch
    {
        ActionPhase.Starting => new ButtonLook(RingArt.Starting, Texts.Get("herdr.starting")),
        ActionPhase.Failed => new ButtonLook(RingArt.Failed, Texts.Get("error." + status.Code, status.Detail ?? "")),
        _ => usual(),
    };
}

/// <summary>A live button: redraws when Herdr or a running action changes, and shows how its own action goes.</summary>
public abstract class HerdrCommandBase : PluginDynamicCommand
{
    protected HerdrCommandBase(string name, string description)
        : base(name, description, "Herdr")
    {
    }

    protected HerdrCommandBase()
    {
    }

    protected HerdrRingPlugin Host => (HerdrRingPlugin)this.Plugin;

    protected Snapshot Now => this.Host.State.Now;

    protected HerdrActions Actions => this.Host.Actions;

    /// <summary>Null when a click has nothing to do.</summary>
    protected abstract Func<Task>? ActionFor(string parameter);

    protected abstract ButtonLook LookOf(string parameter);

    protected virtual void OnChanged() => this.ActionImageChanged();

    protected override bool OnLoad()
    {
        this.Host.State.Changed += this.OnChanged;
        this.Actions.Changed += this.OnChanged;
        return true;
    }

    protected override bool OnUnload()
    {
        this.Host.State.Changed -= this.OnChanged;
        this.Actions.Changed -= this.OnChanged;
        return true;
    }

    protected override void RunCommand(string actionParameter)
    {
        if (this.ActionFor(actionParameter ?? "") is { } action)
        {
            _ = this.Actions.Run(this.Key(actionParameter), action);
        }
    }

    protected override BitmapImage GetCommandImage(string actionParameter, PluginImageSize imageSize)
    {
        var look = this.CurrentLook(actionParameter);
        // The ring shrinks vector images to 32 of 48 px, a bitmap fills the button.
        return BitmapImageExtensions.VectorToBitmap(BitmapImage.FromSvg(look.Svg), imageSize);
    }

    protected override string GetCommandDisplayName(string actionParameter, PluginImageSize imageSize) => this.CurrentLook(actionParameter).Label;

    private string Key(string? parameter) => $"{this.GetType().Name} {parameter}".TrimEnd();

    private ButtonLook CurrentLook(string? parameter) =>
        ButtonLook.For(this.Actions.StatusOf(this.Key(parameter)), () => this.LookOf(parameter ?? ""));
}
