using System.Globalization;
using System.Xml.Linq;
using HerdrRing.Core;

namespace HerdrRing.Tests;

public class RingArtTests
{
    private static readonly Project Shop = new("sp1", "shop", @"C:\Shop");
    private static readonly Mod Plain = new("my-mod", "My mod", null);

    // Runs before RingArt builds its constants. Polish writes 0,5, which breaks SVG numbers.
    static RingArtTests() => CultureInfo.CurrentCulture = new CultureInfo("pl-PL");

    public static TheoryData<string, string> Drawings() => new()
    {
        { "Agents", RingArt.Agents }, { "Projects", RingArt.Projects }, { "NewAgent", RingArt.NewAgent }, { "Mods", RingArt.Mods },
        { "Terminal", RingArt.Terminal }, { "Changes", RingArt.Changes }, { "Palette", RingArt.Palette }, { "Calm", RingArt.Calm },
        { "Empty", RingArt.Empty }, { "Failed", RingArt.Failed }, { "Starting", RingArt.Starting }, { "Off", RingArt.Off },
        { "Waiting", RingArt.Waiting(12) },
        { "Herdr clear", RingArt.Herdr(new RingView(RingState.Clear)) },
        { "Herdr working", RingArt.Herdr(new RingView(RingState.Working, 3)) },
        { "Herdr waiting", RingArt.Herdr(new RingView(RingState.Waiting, 2)) },
        { "Agent blocked", RingArt.Agent("codex", AgentStatus.Blocked) },
        { "Agent working", RingArt.Agent("opencode", AgentStatus.Working) },
        { "Agent done", RingArt.Agent("pi", AgentStatus.Done) },
        { "Agent idle", RingArt.Agent("../../secret", AgentStatus.Idle) },
        { "New agent", RingArt.NewAgentOf("claude") },
        { "Tile", RingArt.Tile(Shop) }, { "Tile recent", RingArt.Tile(Shop with { Id = null }) },
        { "Mod", RingArt.Mod(Plain) }, { "Mod in", RingArt.ModIn(Plain, Shop) }, { "Missing", RingArt.Missing("my-mod") },
    };

    [Theory]
    [MemberData(nameof(Drawings))]
    public void Every_drawing_is_valid_svg_with_plain_numbers(string name, string svg)
    {
        Assert.Equal("0 0 100 100", XElement.Parse(svg).Attribute("viewBox")?.Value);
        Assert.False(System.Text.RegularExpressions.Regex.IsMatch(svg, @"(?:\s(?:width|height|x|y|r|cx|cy|opacity|stroke-width)=""|scale\(|translate\()-?\d+,\d"), name);
    }

    [Fact]
    public void Each_state_of_an_agent_looks_different()
    {
        var looks = new[] { AgentStatus.Blocked, AgentStatus.Working, AgentStatus.Done, AgentStatus.Idle }.Select(s => RingArt.Agent("codex", s));
        Assert.Equal(4, looks.Distinct().Count());
        Assert.Equal(RingArt.Off, RingArt.Herdr(RingView.Offline));
    }

    [Fact]
    public void Names_are_escaped() => Assert.Contains("&lt;", RingArt.Tile(new Project(null, "<x", @"C:\x")));

    [Fact]
    public void Colour_belongs_to_the_folder()
    {
        static string Colour(string folder) => XElement.Parse(RingArt.Tile(new Project("1", "a", folder))).Elements().Last(e => e.Name.LocalName == "rect").Attribute("stroke")!.Value;
        Assert.Equal(Colour(@"C:\A"), Colour(@"c:\a\"));
        Assert.True(Enumerable.Range(0, 30).Select(i => Colour($@"C:\p{i}")).Distinct().Count() > 3);
    }
}
