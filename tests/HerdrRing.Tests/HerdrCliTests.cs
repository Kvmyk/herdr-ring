using HerdrRing.Core;

namespace HerdrRing.Tests;

public class HerdrCliTests
{
    [Fact]
    public async Task Returns_code_and_output()
    {
        var r = await new HerdrCli("cmd.exe").RunAsync("/c", "echo hello& exit 3");
        Assert.Equal((3, "hello"), (r.Code, r.Text.Trim()));
    }

    [Fact]
    public async Task Slow_command_is_killed_and_reported()
    {
        var r = await new HerdrCli("ping.exe", TimeSpan.FromMilliseconds(300)).RunAsync("-n", "10", "127.0.0.1");
        Assert.Equal(-1, r.Code);
        Assert.Contains("did not answer", r.Text);
    }

    [Fact]
    public async Task Missing_program_is_reported()
    {
        var cli = new HerdrCli(@"C:\none\herdr-app.exe");
        Assert.False(cli.IsInstalled);
        Assert.Equal(-1, (await cli.RunAsync("ls")).Code);
    }

    [Fact]
    public void Reads_space_and_overlays()
    {
        var (space, overlays) = HerdrStatus.Parse("""{"space":"sp1","overlays":[{"mod":"notes"},"palette"]}""");
        Assert.Equal("sp1", space);
        Assert.Equal(2, overlays.Count);
        Assert.Contains("notes", overlays[0]);
    }
}
