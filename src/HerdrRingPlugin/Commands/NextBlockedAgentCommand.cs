namespace Loupedeck.HerdrRingPlugin;

using HerdrRing.Core;

/// <summary>Shows how many agents wait for the user; a click opens the one waiting longest.</summary>
/// <remarks>Do not rename: buttons people already placed are bound to this class name.</remarks>
public class NextBlockedAgentCommand : HerdrCommandBase
{
    public NextBlockedAgentCommand()
        : base("Waiting for you", "Shows waiting Herdr agents and opens the one waiting longest")
    {
    }

    protected override Func<Task>? ActionFor(string parameter) =>
        this.Now.View.Target is { } agent ? () => this.Actions.OpenAgentAsync(agent.Terminal) : null;

    protected override ButtonLook LookOf(string parameter) => this.Now.View is { State: RingState.Waiting } view
        ? new ButtonLook(RingArt.Waiting(view.Count), Texts.Get("waiting.some", view.Count))
        : new ButtonLook(RingArt.Calm, Texts.Get("waiting.none"));
}
