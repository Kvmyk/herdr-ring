using System.Xml.Linq;
using HerdrRing.Core;

namespace HerdrRing.Tests;

public sealed class LogoReaderTests : IDisposable
{
    private readonly TempFolder _temp = new();

    public void Dispose() => _temp.Dispose();

    [Fact]
    public void White_tile_under_a_coloured_mark_is_dropped() =>
        Assert.DoesNotContain("#fff", this.Read("""<path d="M0 0h24v24H0z" fill="#fff"/><path d="M2 2h9v9z" fill="#3941FF"/>"""));

    [Fact]
    public void All_white_mark_is_kept_whole()
    {
        var logo = this.Read("""<path d="M1 1z" fill="#fff"/><path d="M2 2z" fill="#fff"/>""");
        Assert.Equal(2, XElement.Parse(logo!).Elements().Count());
    }

    [Fact]
    public void Text_colour_becomes_ivory() => Assert.Contains("#f4f1e9", this.Read("""<path d="M1 1z" fill="currentColor"/>"""));

    [Theory]
    [InlineData("0 0 50 50", "scale(2) translate(0 0)")]
    [InlineData("10,20,50,25", "scale(2) translate(-10 -7.5)")] // wide logos are centred
    public void Any_size_is_fitted_into_100(string box, string transform) =>
        Assert.Contains(transform, LogoReader.Read(_temp.Write("a.svg", $"""<svg xmlns="http://www.w3.org/2000/svg" viewBox="{box}"><path d="M0 0z"/></svg>""")));

    [Theory]
    [InlineData("<script>x</script>")]
    [InlineData("<image href=\"file:///C:/secret.png\"/>")]
    [InlineData("<use href=\"http://example.com/a.svg#b\"/>")]
    [InlineData("<rect fill=\"url(http://example.com/a.svg#b)\"/>")]
    [InlineData("<style>@import 'http://example.com/a.css';</style>")]
    public void Logos_that_reach_outside_the_file_are_refused(string content) => Assert.Null(this.Read(content)); // mods come from anyone

    [Fact]
    public void Links_inside_the_file_are_fine() => Assert.NotNull(this.Read("""<path id="a" d="M0 0z"/><use href="#a" fill="url(#g)"/>"""));

    [Fact]
    public void Unreadable_files_give_nothing()
    {
        Assert.Null(LogoReader.Read(Path.Combine(_temp.Root, "none.svg")));
        Assert.Null(LogoReader.Read(_temp.Write("broken.svg", "<svg")));
        Assert.Null(LogoReader.Read(_temp.Write("nobox.svg", "<svg xmlns=\"http://www.w3.org/2000/svg\"/>")));
        Assert.Null(LogoReader.Read(_temp.Write("dtd.svg", "<!DOCTYPE svg [<!ENTITY a \"b\">]><svg viewBox=\"0 0 1 1\">&a;</svg>")));
        Assert.Null(LogoReader.Read(_temp.Write("big.svg", $"<svg viewBox=\"0 0 1 1\"><!--{new string('x', 210_000)}--></svg>")));
    }

    [Fact]
    public void Changed_file_is_read_again()
    {
        var file = _temp.Write("a.svg", """<svg viewBox="0 0 1 1"><path d="M1 1z"/></svg>""");
        Assert.Contains("M1 1z", LogoReader.Read(file));
        File.WriteAllText(file, """<svg viewBox="0 0 1 1"><path d="M2 2z"/></svg>""");
        File.SetLastWriteTimeUtc(file, DateTime.UtcNow.AddMinutes(1));
        Assert.Contains("M2 2z", LogoReader.Read(file));
    }

    private string? Read(string content) =>
        LogoReader.Read(_temp.Write("a.svg", $"""<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 24 24"><title>x</title>{content}</svg>"""));
}
