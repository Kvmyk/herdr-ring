namespace Loupedeck.HerdrRingPlugin;

/// <summary>Stage 2 probe: a number and color that change every second, and a log entry per click.</summary>
public class HerdrTestCommand : PluginDynamicCommand
{
    private static readonly BitmapColor[] Colors = [new(180, 40, 40), new(40, 120, 60), new(40, 80, 170)];

    private Timer? _timer;
    private int _count;

    public HerdrTestCommand() : base("Herdr Test", "Counts seconds and logs clicks", "Herdr")
    {
    }

    protected override bool OnLoad()
    {
        _timer = new Timer(_ => { Interlocked.Increment(ref _count); this.ActionImageChanged(); }, null, 1000, 1000);
        return true;
    }

    protected override bool OnUnload()
    {
        _timer?.Dispose();
        return true;
    }

    protected override void RunCommand(string actionParameter) => this.Plugin.Log.Info($"Herdr Test clicked at {_count}");

    protected override BitmapImage GetCommandImage(string actionParameter, PluginImageSize imageSize)
    {
        var count = _count;
        using var builder = new BitmapBuilder(imageSize);
        builder.Clear(Colors[count % Colors.Length]);
        builder.DrawText((count % 1000).ToString(), 0, 0, builder.Width, builder.Height, BitmapColor.White, builder.Height / 3);
        return builder.ToImage();
    }
}
