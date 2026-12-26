namespace Loupedeck.HerdrRingPlugin;

using HerdrRing.Core;

/// <summary>Shows whether an agent waits for the user; a click opens the one waiting longest.</summary>
public class NextBlockedAgentCommand : PluginDynamicCommand
{
    public NextBlockedAgentCommand()
        : base("Next blocked agent", "Shows waiting Herdr agents and opens the one waiting longest", "Herdr")
    {
    }

    private HerdrMonitor Monitor => ((HerdrRingPlugin)this.Plugin).Monitor;

    protected override bool OnLoad()
    {
        this.Monitor.Changed += this.Redraw;
        return true;
    }

    protected override bool OnUnload()
    {
        this.Monitor.Changed -= this.Redraw;
        return true;
    }

    protected override void RunCommand(string actionParameter)
    {
        if (this.Monitor.View.Target is { } agent)
        {
            _ = this.OpenAsync(agent);
        }
        else
        {
            this.Plugin.Log.Info($"Click ignored: {this.Monitor.View.Label}");
        }
    }

    protected override BitmapImage GetCommandImage(string actionParameter, PluginImageSize imageSize)
    {
        var view = this.Monitor.View;
        using var b = new BitmapBuilder(imageSize);
        var (background, ink) = view.State switch
        {
            RingState.Waiting => (new BitmapColor(200, 30, 30), BitmapColor.White),
            RingState.Working => (new BitmapColor(240, 190, 30), BitmapColor.Black),
            RingState.Clear => (new BitmapColor(25, 120, 60), BitmapColor.White),
            _ => (new BitmapColor(90, 90, 90), BitmapColor.White),
        };
        b.Clear(background);
        b.DrawText(view.Text, 0, (int)(b.Height * 0.16), b.Width, (int)(b.Height * 0.42), ink, (int)(b.Height * 0.36));
        b.DrawText(view.Label, 0, (int)(b.Height * 0.58), b.Width, (int)(b.Height * 0.24), ink, (int)(b.Height * 0.17));
        return b.ToImage();
    }

    private void Redraw(RingView view) => this.ActionImageChanged();

    private async Task OpenAsync(AgentInfo agent)
    {
        try
        {
            var error = await HerdrApp.FocusAgentAsync(agent.Terminal);
            var window = error is null ? await HerdrWindow.RaiseAsync() : "not raised";
            this.Plugin.Log.Info($"Click: {agent.Terminal} {error ?? "focused"}, window: {window}");
        }
        catch (Exception e)
        {
            this.Plugin.Log.Error(e, $"Could not open {agent.Terminal}");
        }
    }
}
