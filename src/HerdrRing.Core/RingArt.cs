using System.Security;

namespace HerdrRing.Core;

/// <summary>
/// Draws every button as an SVG of 100 x 100. The dark disc is a full square: the ring cuts it to a circle.
/// Colours other than ink and ivory mean a state or a project.
/// </summary>
public static class RingArt
{
    public const string Ivory = "#f4f1e9";
    private const string Ink = "#1b1b1e";
    private const string Red = "#d92d2d";
    private const string Yellow = "#f2c230";
    private const string Green = "#35b46a";
    private const string Blue = "#4a8dff";
    private const string Grey = "#7c7f86";
    private const string Slate = "#4a4f59";
    private const string Dashes = "stroke-dasharray=\"54 17.47\" transform=\"rotate(-60 50 50)\"";
    private const string Bubble = "M28 24h44a10 10 0 0 1 10 10v26a10 10 0 0 1-10 10H53L38 84V70H28a10 10 0 0 1-10-10V34a10 10 0 0 1 10-10Z";

    // A robot is an agent, >_ is a terminal, and a plus makes a new one. Keep the three apart.
    private static readonly string Robot = Line("M36 36h28a11 11 0 0 1 11 11v16a11 11 0 0 1-11 11H36a11 11 0 0 1-11-11V47a11 11 0 0 1 11-11ZM50 36V25M16 50v10M84 50v10M41 64h18", Ivory, 5.5)
        + $"<g fill=\"{Ivory}\"><circle cx=\"50\" cy=\"23\" r=\"4.5\"/><circle cx=\"40\" cy=\"52\" r=\"4.5\"/><circle cx=\"60\" cy=\"52\" r=\"4.5\"/></g>";

    private static readonly string Plus = Badge(Ivory, Line("M77 14.5v17M68.5 23h17", Ink, 5.5));

    private static readonly string[] ProjectColours = ["#7a5af0", "#0e8f8a", "#b4578f", "#a8642a", "#5c8a2e", "#c2453f"];
    private static readonly string LogoPath = ReadLogoPath();

    public static string Agents { get; } = Svg(Disc() + Robot);

    public static string Projects { get; } = Svg(Disc() + Group("translate(-7 -6) scale(1.14)", Line("M25 66V35a5 5 0 0 1 5-5h12l7 8h21a5 5 0 0 1 5 5v23a5 5 0 0 1-5 5H30a5 5 0 0 1-5-5Z", Ivory, 5)));

    public static string NewAgent { get; } = Svg(Disc() + Group("translate(-5 5)", Robot) + Plus);

    public static string Mods { get; } = Svg(Disc() + $"<g transform=\"translate(-7 -7) scale(1.14)\" fill=\"none\" stroke=\"{Ivory}\" stroke-width=\"5\" stroke-linejoin=\"round\"><rect x=\"28\" y=\"30\" width=\"17\" height=\"17\" rx=\"4\"/><rect x=\"28\" y=\"54\" width=\"17\" height=\"17\" rx=\"4\"/><rect x=\"52\" y=\"54\" width=\"17\" height=\"17\" rx=\"4\"/><rect x=\"53\" y=\"27\" width=\"17\" height=\"17\" rx=\"4\" transform=\"rotate(45 61.5 35.5)\"/></g>");

    public static string Terminal { get; } = Svg(Disc() + Line("M24 38l18 17-18 17M50 73h24", Ivory, 8) + Plus);

    public static string Changes { get; } = Svg(Disc() + Group("translate(17 17) scale(2.75)", Line("M8.6 6a2.6 2.6 0 1 1-5.2 0a2.6 2.6 0 1 1 5.2 0M20.6 18a2.6 2.6 0 1 1-5.2 0a2.6 2.6 0 1 1 5.2 0M6 8.6V14a4 4 0 0 0 4 4h5M12.5 15l3 3-3 3", Ivory, 2.1)));

    public static string Palette { get; } = Svg(Disc() + Line("M25 45a20 20 0 1 0 40 0a20 20 0 1 0-40 0M60 60l16 16", Ivory, 6));

    public static string Calm { get; } = Svg(Disc() + Line(Bubble, Ivory, 5) + Line("M37 47l9 9 17-18", Green, 7));

    public static string Empty { get; } = Svg(Disc() + $"<circle cx=\"50\" cy=\"50\" r=\"5\" fill=\"{Grey}\"/>");

    public static string Failed { get; } = Svg(Disc() + Rim(Red) + Line("M50 28v28M50 71v.2", Red, 9));

    public static string Starting { get; } = Svg(Disc() + Rim(Ivory, "stroke-dasharray=\"75 211\" transform=\"rotate(-90 50 50)\"") + HerdrLogo(.8));

    public static string Off { get; } = Svg(Disc() + Rim(Grey, "stroke-dasharray=\"4 10.3\"") + HerdrLogo(.5));

    public static string Waiting(int count) => Svg(Disc(Red) + $"<path d=\"{Bubble}\" fill=\"{Ivory}\"/>" + Text($"{count}", 50, 61, 39, Red));

    public static string Herdr(RingView view) => view.State switch
    {
        RingState.Waiting => Svg(Disc(Red) + HerdrLogo(1) + Badge(Ivory, Text($"{view.Count}", 77, 32, 25, Red))),
        RingState.Working => Svg(Disc() + Rim(Yellow, Dashes) + HerdrLogo(1) + Badge(Yellow, Text($"{view.Count}", 77, 32, 25, Ink))),
        RingState.Clear => Svg(Disc() + Rim(Green) + HerdrLogo(1)),
        _ => Off,
    };

    public static string Agent(string app, AgentStatus status) => Svg(Disc() + status switch
    {
        AgentStatus.Blocked or AgentStatus.Error => Rim(Red) + AgentLogo(app, 46) + Badge(Red, Line("M77 14v10M77 31.5v.2", Ivory, 5.5)),
        AgentStatus.Working => Rim(Yellow, Dashes) + AgentLogo(app, 46),
        AgentStatus.Done => Rim(Blue) + AgentLogo(app, 46) + Badge(Blue, Line("M70 23.5l5 5 9-10", Ivory, 5)),
        _ => AgentLogo(app, 46),
    });

    public static string NewAgentOf(string app) => Svg(Disc() + AgentLogo(app, 54));

    /// <summary>Filled when the project is open, an outline when it was used before.</summary>
    public static string Tile(Project project) => Svg(Disc() + Tile(project.Initials, Colour(project.Folder), project.IsOpen));

    public static string Mod(Mod mod) => Svg(Disc() + ModMark(mod));

    public static string ModIn(Mod mod, Project project) => Svg(Disc() + Group("translate(15 5) scale(.7)", ModMark(mod))
        + $"<rect x=\"29\" y=\"60\" width=\"42\" height=\"28\" rx=\"9\" fill=\"{Colour(project.Folder)}\"/>" + Text(project.Initials, 50, 81.5, 21));

    public static string Missing(string name) => Svg(Disc() + $"<g opacity=\".5\">{Tile(Initials.Of(name), Slate, true)}</g>");

    private static string Svg(string body) => $"<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"256\" height=\"256\" viewBox=\"0 0 100 100\">{body}</svg>";

    private static string Disc(string fill = Ink) =>
        $"<rect width=\"100\" height=\"100\" fill=\"{fill}\"/><circle cx=\"50\" cy=\"50\" r=\"49\" fill=\"none\" stroke=\"#ffffff\" stroke-opacity=\".22\" stroke-width=\"2\"/>";

    private static string Rim(string colour, string extra = "") => $"<circle cx=\"50\" cy=\"50\" r=\"45.5\" fill=\"none\" stroke=\"{colour}\" stroke-width=\"7\" {extra}/>";

    private static string Group(string transform, string body) => $"<g transform=\"{transform}\">{body}</g>";

    private static string Text(string text, double x, double y, int size, string colour = Ivory) => FormattableString.Invariant(
        $"<text x=\"{x}\" y=\"{y}\" text-anchor=\"middle\" font-family=\"Segoe UI\" font-weight=\"800\" font-size=\"{size}\" fill=\"{colour}\">{SecurityElement.Escape(text)}</text>");

    private static string Line(string path, string colour, double width) => FormattableString.Invariant(
        $"<path d=\"{path}\" fill=\"none\" stroke=\"{colour}\" stroke-width=\"{width}\" stroke-linecap=\"round\" stroke-linejoin=\"round\"/>");

    private static string Badge(string colour, string mark) =>
        Group("translate(-4 4)", $"<circle cx=\"77\" cy=\"23\" r=\"20\" fill=\"{Ink}\"/><circle cx=\"77\" cy=\"23\" r=\"16.5\" fill=\"{colour}\"/>{mark}");

    private static string Tile(string initials, string colour, bool filled) =>
        $"<rect x=\"21\" y=\"21\" width=\"58\" height=\"58\" rx=\"16\" fill=\"{(filled ? colour : Ink)}\" stroke=\"{colour}\" stroke-width=\"5\"/>" + Text(initials, 50, 61, 31);

    private static string HerdrLogo(double opacity) => FormattableString.Invariant(
        $"<g transform=\"translate(22 22) scale(.56)\" opacity=\"{opacity}\"><path transform=\"scale(.1309) translate(-130 -130) translate(-80 967) scale(.22 -.22)\" d=\"{LogoPath}\" fill=\"{Ivory}\"/></g>");

    /// <summary>Herdr ships the logos of the agents it knows, so they are read from there.</summary>
    private static string AgentLogo(string app, int size)
    {
        // The files leave different margins; this makes the marks look equally big.
        var k = size * (app switch { "opencode" => 1.2, "pi" or "codex" => 1.4, _ => 1.08 }) / 100;
        var names = app.All(c => char.IsAsciiLetterOrDigit(c) || c == '-') ? new[] { app, app.Split('-')[0], "agent" } : ["agent"];
        var logo = names.Where(n => n.Length > 0).Select(n => LogoReader.Read(Path.Combine(HerdrPaths.Icons, n + ".svg"))).FirstOrDefault(l => l is not null);
        return FormattableString.Invariant($"<g transform=\"translate({50 - (50 * k)} {50 - (50 * k)}) scale({k})\">{logo ?? Text(Initials.Of(app), 50, 72, 60)}</g>");
    }

    private static string ModMark(Mod mod)
    {
        var logo = mod.LogoPath is null ? null : LogoReader.Read(mod.LogoPath);
        return logo is null ? Tile(Initials.Of(mod.Name), Slate, true)
            : Path.GetFileName(mod.LogoPath) == "logo.svg" ? Group("translate(9 9) scale(.82)", logo) // a logo brings its own tile
            : Group("translate(20 20) scale(.6)", logo);
    }

    private static string Colour(string folder)
    {
        var hash = folder.TrimEnd('\\', '/').ToLowerInvariant().Aggregate(17, (h, c) => unchecked((h * 31) + c));
        return ProjectColours[(int)((uint)hash % ProjectColours.Length)];
    }

    private static string ReadLogoPath()
    {
        using var stream = typeof(RingArt).Assembly.GetManifestResourceStream("herdr-logo-path.txt")!;
        return new StreamReader(stream).ReadToEnd().Trim();
    }
}
