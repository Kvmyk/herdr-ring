namespace Loupedeck.HerdrRingPlugin;

using HerdrRing.Core;

/// <summary>The one button for the ordinary ring: starts Herdr, shows it, or goes to the agent waiting longest.</summary>
public class HerdrCommand : HerdrCommandBase
{
    public HerdrCommand()
        : base("Herdr", "Starts Herdr, shows its window, or opens the agent waiting longest")
    {
    }

    protected override Func<Task> ActionFor(string parameter) =>
        this.Now.View.Target is { } agent ? () => this.Actions.OpenAgentAsync(agent.Terminal) : this.Actions.ShowAsync;

    protected override ButtonLook LookOf(string parameter)
    {
        var view = this.Now.View;
        var label = !this.Host.Cli.IsInstalled ? Texts.Get("error.notInstalled")
            : view.State == RingState.Waiting ? Texts.Get("waiting.some", view.Count)
            : "Herdr";
        return new ButtonLook(RingArt.Herdr(view), label);
    }
}
