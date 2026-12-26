namespace Loupedeck.HerdrRingPlugin;

using System.Globalization;
using HerdrRing.Core;

/// <summary>Numbered buttons that together show a list. They fill the folders of the ring.</summary>
public abstract class SlotCommand<T> : HerdrCommandBase
    where T : class
{
    private readonly SlotMemory<T> _shown = new();

    protected SlotCommand(string name, int count)
    {
        for (var i = 1; i <= count; i++)
        {
            this.AddParameter(i.ToString(CultureInfo.InvariantCulture), $"{name} {i}", "Herdr lists");
        }
    }

    protected abstract IReadOnlyList<T> Items { get; }

    protected abstract ButtonLook ItemLook(T item);

    protected abstract Task OpenAsync(T item);

    protected virtual ButtonLook EmptyLook(int slot) => new(RingArt.Empty, Texts.Get("slot.empty"));

    protected override ButtonLook LookOf(string parameter)
    {
        if (!TrySlot(parameter, out var slot))
        {
            return new ButtonLook(RingArt.Empty, Texts.Get("slot.empty"));
        }

        var items = this.Items;
        var item = slot < items.Count ? items[slot] : null;
        _shown.Drawn(slot, item);
        return item is null ? this.EmptyLook(slot) : this.ItemLook(item);
    }

    protected override Func<Task>? ActionFor(string parameter) =>
        TrySlot(parameter, out var slot) && _shown.Clicked(slot) is { } item ? () => this.OpenAsync(item) : null;

    private static bool TrySlot(string parameter, out int slot)
    {
        var ok = int.TryParse(parameter, NumberStyles.None, CultureInfo.InvariantCulture, out var number) && number > 0;
        slot = number - 1;
        return ok;
    }
}

public class AgentSlot() : SlotCommand<AgentInfo>("Agent", 8)
{
    protected override IReadOnlyList<AgentInfo> Items => this.Now.Agents;

    protected override ButtonLook ItemLook(AgentInfo item) => new(RingArt.Agent(item.App, item.Status), Texts.Agent(item));

    protected override Task OpenAsync(AgentInfo item) => this.Actions.OpenAgentAsync(item.Terminal);
}

public class ProjectSlot() : SlotCommand<Project>("Project", 8)
{
    protected override IReadOnlyList<Project> Items => this.Now.Projects;

    protected override ButtonLook ItemLook(Project item) => new(RingArt.Tile(item), item.ShortName);

    protected override Task OpenAsync(Project item) => this.Actions.OpenProjectAsync(item);
}

public class ModSlot() : SlotCommand<Mod>("Mod", 8)
{
    protected override IReadOnlyList<Mod> Items => this.Now.Mods;

    protected override ButtonLook ItemLook(Mod item) => new(RingArt.Mod(item), item.Title);

    protected override Task OpenAsync(Mod item) => this.Actions.OpenModAsync(item.Name);

    protected override ButtonLook EmptyLook(int slot) =>
        slot == 0 ? new ButtonLook(RingArt.Empty, Texts.Get("mods.none")) : base.EmptyLook(slot);
}

public class NewAgentSlot() : SlotCommand<string>("New agent", 4)
{
    protected override IReadOnlyList<string> Items => ["claude", "codex", "opencode", "pi"];

    protected override ButtonLook ItemLook(string item) => new(RingArt.NewAgentOf(item), Texts.AppName(item));

    protected override Task OpenAsync(string item) => this.Actions.NewAgentAsync(item);
}
