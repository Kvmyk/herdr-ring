namespace Loupedeck.HerdrRingPlugin;

using HerdrRing.Core;

public class TerminalCommand : HerdrCommandBase
{
    public TerminalCommand()
        : base("New terminal", "Opens a terminal tab in the current Herdr project")
    {
    }

    protected override Func<Task> ActionFor(string parameter) => this.Actions.NewTerminalAsync;

    protected override ButtonLook LookOf(string parameter) => new(RingArt.Terminal, Texts.Get("button.terminal"));
}

public class ChangesCommand : HerdrCommandBase
{
    public ChangesCommand()
        : base("Changes", "Shows the git changes of the current Herdr project")
    {
    }

    // The view of changes ships with Herdr as a mod.
    protected override Func<Task> ActionFor(string parameter) => () => this.Actions.OpenModAsync("changes");

    protected override ButtonLook LookOf(string parameter) => new(RingArt.Changes, Texts.Get("button.changes"));
}

public class PaletteCommand : HerdrCommandBase
{
    public PaletteCommand()
        : base("Command palette", "Opens the Herdr command palette")
    {
    }

    protected override Func<Task> ActionFor(string parameter) => this.Actions.OpenPaletteAsync;

    protected override ButtonLook LookOf(string parameter) => new(RingArt.Palette, Texts.Get("button.palette"));
}
