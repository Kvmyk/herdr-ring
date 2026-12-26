using System.Globalization;
using HerdrRing.Core;

namespace HerdrRing.Tests;

public sealed class TextsTests : IDisposable
{
    private static readonly AgentInfo Claude = new("t1", "claude-code", AgentStatus.Blocked, 1, "herdr-mx");

    public void Dispose() => Texts.Culture = null;

    [Theory]
    [InlineData("pl-PL", "Claude Code · herdr-mx · czeka")]
    [InlineData("en-US", "Claude Code · herdr-mx · waiting")]
    [InlineData("de-DE", "Claude Code · herdr-mx · waiting")]
    public void Agent_line_follows_the_language(string culture, string expected)
    {
        Texts.Culture = new CultureInfo(culture);
        Assert.Equal(expected, Texts.Agent(Claude));
    }

    [Fact]
    public void Values_are_filled_in()
    {
        Texts.Culture = new CultureInfo("pl-PL");
        Assert.Equal("Brak modu notes", Texts.Get("error.modMissing", "notes"));
        Assert.Equal("Herdr odmówił: {x}", Texts.Get("error.commandFailed", "{x}"));
    }

    [Fact]
    public void Unknown_agents_keep_their_name() => Assert.Equal("my-agent", Texts.AppName("my-agent"));

    [Theory]
    [InlineData("notInstalled")]
    [InlineData("startTimeout")]
    [InlineData("modMissing")]
    [InlineData("projectMissing")]
    [InlineData("commandFailed")]
    public void Every_failure_has_a_text_in_both_languages(string code)
    {
        Texts.Culture = new CultureInfo("en");
        var english = Texts.Get("error." + code, "x");
        Texts.Culture = new CultureInfo("pl");
        Assert.NotEqual(english, Texts.Get("error." + code, "x"));
    }
}
