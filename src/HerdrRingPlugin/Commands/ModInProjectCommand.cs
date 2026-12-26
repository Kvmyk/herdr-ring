namespace Loupedeck.HerdrRingPlugin;

using HerdrRing.Core;

/// <summary>Opens a chosen mod in a chosen project with one click. Both are picked in Options+.</summary>
public class ModInProjectCommand : ActionEditorCommand
{
    private const string ModField = "mod";
    private const string ProjectField = "project";
    private const string LastProject = "last";

    public ModInProjectCommand()
    {
        this.Name = "ModInProject";
        this.DisplayName = "Mod in a project";
        this.Description = "Starts Herdr if needed, goes to the project and opens the mod";
        this.GroupName = "Herdr";
        this.ActionEditor.AddControlEx(new ActionEditorListbox(ModField, "Mod", "A mod you installed in Herdr"));
        this.ActionEditor.AddControlEx(new ActionEditorListbox(ProjectField, "Project", "Where to open it"));
        this.ActionEditor.ListboxItemsRequested += this.FillList;
    }

    private HerdrRingPlugin Host => (HerdrRingPlugin)this.Plugin;

    protected override bool OnLoad()
    {
        this.Host.State.Changed += this.ActionImageChanged;
        this.Host.Actions.Changed += this.ActionImageChanged;
        return true;
    }

    protected override bool OnUnload()
    {
        this.Host.State.Changed -= this.ActionImageChanged;
        this.Host.Actions.Changed -= this.ActionImageChanged;
        return true;
    }

    protected override bool RunCommand(ActionEditorActionParameters actionParameters)
    {
        var (mod, folder) = Read(actionParameters);
        if (mod is null)
        {
            return false;
        }

        _ = this.Host.Actions.Run(Key(mod, folder), () => this.Host.Actions.OpenModAsync(mod, folder));
        return true;
    }

    protected override BitmapImage GetCommandImage(ActionEditorActionParameters actionParameters, int imageWidth, int imageHeight) =>
        BitmapImageExtensions.VectorToBitmap(BitmapImage.FromSvg(this.LookOf(actionParameters).Svg), imageWidth, imageHeight);

    protected override string GetCommandDisplayName(ActionEditorActionParameters actionParameters) => this.LookOf(actionParameters).Label;

    private static string Key(string mod, string? folder) => $"{nameof(ModInProjectCommand)} {mod} {folder}";

    /// <summary>No folder means the project used last.</summary>
    private static (string? Mod, string? Folder) Read(ActionEditorActionParameters parameters)
    {
        var mod = parameters.TryGetString(ModField, out var m) && m.Length > 0 ? m : null;
        var folder = parameters.TryGetString(ProjectField, out var p) && p.Length > 0 && p != LastProject ? p : null;
        return (mod, folder);
    }

    private ButtonLook LookOf(ActionEditorActionParameters parameters)
    {
        var (name, folder) = Read(parameters);
        if (name is null)
        {
            return new ButtonLook(RingArt.Mods, Texts.Get("mod.choose"));
        }

        return ButtonLook.For(this.Host.Actions.StatusOf(Key(name, folder)), () =>
        {
            var now = this.Host.State.Now;
            if (now.Mods.FirstOrDefault(m => m.Name == name) is not { } mod)
            {
                return new ButtonLook(RingArt.Missing(name), Texts.Get("error.modMissing", name));
            }

            var project = folder is null ? now.LastProject : now.Projects.FirstOrDefault(p => Project.SameFolder(p.Folder, folder)) ?? new Project(null, folder, folder);
            return project is null
                ? new ButtonLook(RingArt.Mod(mod), mod.Title)
                : new ButtonLook(RingArt.ModIn(mod, project), Texts.Get("mod.in", mod.Title, project.ShortName));
        });
    }

    private void FillList(object? sender, ActionEditorListboxItemsRequestedEventArgs e)
    {
        var now = this.Host.State.Now;
        if (e.ControlName == ModField)
        {
            foreach (var mod in now.Mods)
            {
                e.AddItem(mod.Name, mod.Title, "");
            }
        }
        else if (e.ControlName == ProjectField)
        {
            e.AddItem(LastProject, Texts.Get("project.last"), "");
            foreach (var project in now.Projects)
            {
                e.AddItem(project.Folder, project.ShortName, project.Folder);
            }
        }
    }
}
