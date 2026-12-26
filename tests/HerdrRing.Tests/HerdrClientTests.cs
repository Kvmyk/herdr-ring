using System.IO.Pipes;
using HerdrRing.Core;

namespace HerdrRing.Tests;

[System.Runtime.Versioning.SupportedOSPlatform("windows")]
public class HerdrClientTests
{
    private const string Reply = """{"jsonrpc":"2.0","id":1,"result":{"terminals":[{"address":"t1","state":"live","status":null,"status_ms":5,"cwd":"C:/x","labels":{}},{"address":"t2","state":"live","status":{"state":"blocked","app":"claude-code"},"status_ms":42,"cwd":"C:/x","labels":{"where":"api / fix"}}]}}""";

    [Fact]
    public void Skips_plain_shells_and_reads_agent_fields()
    {
        var agent = Assert.Single(HerdrClient.ParseAgents(Reply));
        Assert.Equal(new AgentInfo("t2", "claude-code", AgentStatus.Blocked, 42, "api / fix"), agent);
    }

    [Fact]
    public void Unrecognized_status_is_unknown() => Assert.Equal(AgentStatus.Unknown, HerdrClient.ParseStatus("thinking"));

    [Fact]
    public async Task Reports_offline_then_reconnects_after_a_restart()
    {
        var name = $"herdr-ring-test-{Guid.NewGuid():N}";
        using var client = new HerdrClient(name, TimeSpan.FromMilliseconds(500));
        await Assert.ThrowsAsync<HerdrUnavailableException>(() => client.GetAgentsAsync());

        for (var run = 0; run < 2; run++)
        {
            var server = ServeOnceAsync(name, answer: true);
            Assert.Single(await client.GetAgentsAsync());
            await server;
            await Assert.ThrowsAsync<HerdrUnavailableException>(() => client.GetAgentsAsync());
        }
    }

    [Fact]
    public async Task Silent_server_times_out()
    {
        var name = $"herdr-ring-test-{Guid.NewGuid():N}";
        using var client = new HerdrClient(name, TimeSpan.FromMilliseconds(500));
        var server = ServeOnceAsync(name, answer: false);
        var error = await Assert.ThrowsAsync<HerdrUnavailableException>(() => client.GetAgentsAsync());
        Assert.Contains("no answer", error.Message);
        await server;
    }

    private static async Task ServeOnceAsync(string name, bool answer)
    {
        await using var pipe = new NamedPipeServerStream(name, PipeDirection.InOut, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous);
        await pipe.WaitForConnectionAsync();
        using var reader = new StreamReader(pipe, leaveOpen: true);
        await reader.ReadLineAsync();
        if (answer)
        {
            await pipe.WriteAsync(System.Text.Encoding.UTF8.GetBytes(Reply + "\n"));
            pipe.WaitForPipeDrain();
        }
        else
        {
            await reader.ReadLineAsync(); // ends when the client gives up
        }
    }
}
