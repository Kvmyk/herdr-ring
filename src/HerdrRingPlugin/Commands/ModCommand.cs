namespace Loupedeck.HerdrRingPlugin;

using HerdrRing.Core;

/// <summary>One button per mod the user installed, to pin in any ring. Starts Herdr when it is closed.</summary>
public class ModCommand : HerdrCommandBase
{
    private readonly Lock _gate = new();
    private IReadOnlyList<Mod> _listed = [];

    protected override bool OnLoad()
    {
        this.ListMods();
        return base.OnLoad();
    }

    protected override void OnChanged()
    {
        this.ListMods();
        base.OnChanged();
    }

    protected override Func<Task>? ActionFor(string parameter) => parameter.Length > 0 ? () => this.Actions.OpenModAsync(parameter) : null;

    protected override ButtonLook LookOf(string parameter) => this.Now.Mods.FirstOrDefault(m => m.Name == parameter) is { } mod
        ? new ButtonLook(RingArt.Mod(mod), mod.Title)
        : new ButtonLook(RingArt.Missing(parameter), Texts.Get("error.modMissing", parameter));

    private void ListMods()
    {
        var mods = this.Now.Mods;
        lock (_gate)
        {
            if (mods.SequenceEqual(_listed))
            {
                return;
            }

            _listed = mods;
            this.RemoveAllParameters();
            foreach (var mod in mods)
            {
                this.AddParameter(mod.Name, mod.Title, "Mods");
            }
        }

        this.ParametersChanged();
    }
}
