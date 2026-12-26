using HerdrRing.Core;

if (args is ["--focus", var terminal])
{
    var result = await new HerdrCli().RunAsync("do", "agent.focus", "--terminal", terminal);
    Console.WriteLine(result.Code == 0 ? $"focused {terminal}" : $"focus failed: {result.Text.Trim()}");
    return result.Code == 0 ? 0 : 1;
}

if (args.Length > 0)
{
    Console.WriteLine("Usage: HerdrRing.Console [--focus <terminal>]");
    return 2;
}

using var stop = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) => { e.Cancel = true; stop.Cancel(); };
using var client = new HerdrClient();
Console.WriteLine($"Polling {HerdrClient.DefaultPipeName()} every second. Ctrl+C stops.");

// Prints only when something changed; "lag" is the delay between Herdr's change and this line.
string? last = null;
try
{
    while (true)
    {
        string now;
        try
        {
            var agents = await client.GetAgentsAsync(stop.Token);
            now = agents.Count == 0 ? "online, no agents" : string.Join("\n", agents.Select(a => $"  {a.Terminal,-6} {a.Status,-8} since={a.StatusSinceMs} {a.App} [{a.Where}]"));
            if (now != last)
            {
                var newest = agents.Max(a => a.StatusSinceMs);
                Console.WriteLine($"{DateTime.Now:HH:mm:ss.fff} lag={(newest is null ? "-" : DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() - newest)} ms\n{now}");
            }
        }
        catch (HerdrUnavailableException e)
        {
            now = "offline";
            if (now != last)
            {
                Console.WriteLine($"{DateTime.Now:HH:mm:ss.fff} Herdr offline ({e.Message}), retrying");
            }
        }

        last = now;
        await Task.Delay(1000, stop.Token);
    }
}
catch (OperationCanceledException)
{
    return 0;
}
