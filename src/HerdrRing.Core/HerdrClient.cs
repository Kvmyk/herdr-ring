using System.IO.Pipes;
using System.Text;
using System.Text.Json;

namespace HerdrRing.Core;

public sealed class HerdrUnavailableException(string message, Exception? inner = null) : Exception(message, inner);

/// <summary>
/// Reads agents from herdr-core over its named pipe (JSON-RPC, one line per message).
/// Keeps one connection and drops it after any failure, so the next call reconnects.
/// Not thread-safe: use from one polling loop.
/// </summary>
public sealed class HerdrClient(string? pipeName = null, TimeSpan? timeout = null) : IDisposable
{
    private const string PipePrefix = @"\\.\pipe\";

    private readonly string _pipeName = pipeName ?? DefaultPipeName();
    private readonly TimeSpan _timeout = timeout ?? TimeSpan.FromSeconds(2);
    private NamedPipeClientStream? _pipe;
    private StreamReader? _reader;
    private int _nextId;

    public static string DefaultPipeName()
    {
        var socket = Environment.GetEnvironmentVariable("HC_SOCKET");
        if (!string.IsNullOrEmpty(socket))
        {
            return socket.StartsWith(PipePrefix, StringComparison.OrdinalIgnoreCase) ? socket[PipePrefix.Length..] : socket;
        }

        var session = Environment.GetEnvironmentVariable("HC_SESSION");
        return $"herdr-core-{Environment.UserName}-{(string.IsNullOrEmpty(session) ? "default" : session)}.sock";
    }

    public async Task<IReadOnlyList<AgentInfo>> GetAgentsAsync(CancellationToken cancel = default)
    {
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancel);
        limit.CancelAfter(_timeout);
        try
        {
            return ParseAgents(await RequestAsync("terminal.list", limit.Token));
        }
        catch (Exception e)
        {
            Disconnect();
            if (cancel.IsCancellationRequested)
            {
                throw new OperationCanceledException(cancel);
            }

            if (e is OperationCanceledException)
            {
                throw new HerdrUnavailableException($"no answer from {_pipeName} within {_timeout.TotalSeconds:0.#} s", e);
            }

            if (e is IOException or UnauthorizedAccessException or JsonException or InvalidOperationException or KeyNotFoundException)
            {
                throw new HerdrUnavailableException(e.Message, e);
            }

            throw;
        }
    }

    /// <summary>Terminals that never reported a status are plain shells, not agents.</summary>
    public static IReadOnlyList<AgentInfo> ParseAgents(string json)
    {
        using var doc = JsonDocument.Parse(json);
        if (doc.RootElement.TryGetProperty("error", out var error))
        {
            throw new InvalidOperationException($"Herdr error: {error}");
        }

        var agents = new List<AgentInfo>();
        foreach (var t in doc.RootElement.GetProperty("result").GetProperty("terminals").EnumerateArray())
        {
            if (Text(t, "state") != "live" || !t.TryGetProperty("status", out var status) || status.ValueKind != JsonValueKind.Object)
            {
                continue;
            }

            long? since = t.TryGetProperty("status_ms", out var ms) && ms.ValueKind == JsonValueKind.Number ? ms.GetInt64() : null;
            var where = t.TryGetProperty("labels", out var labels) ? Text(labels, "where") : null;
            agents.Add(new AgentInfo(t.GetProperty("address").GetString()!, Text(status, "app") ?? "agent",
                ParseStatus(Text(status, "state")), since, where ?? Text(t, "cwd") ?? ""));
        }

        return agents;
    }

    public static AgentStatus ParseStatus(string? word) => word switch
    {
        "idle" => AgentStatus.Idle,
        "done" => AgentStatus.Done,
        "working" => AgentStatus.Working,
        "blocked" => AgentStatus.Blocked,
        "error" => AgentStatus.Error,
        _ => AgentStatus.Unknown,
    };

    public void Dispose() => Disconnect();

    private static string? Text(JsonElement e, string name) =>
        e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;

    private async Task<string> RequestAsync(string method, CancellationToken cancel)
    {
        if (_pipe is null)
        {
            _pipe = new NamedPipeClientStream(".", _pipeName, PipeDirection.InOut, PipeOptions.Asynchronous);
            await _pipe.ConnectAsync(cancel);
            _reader = new StreamReader(_pipe, new UTF8Encoding(false));
        }

        var id = ++_nextId;
        var request = JsonSerializer.Serialize(new { jsonrpc = "2.0", id, method, @params = new { } }) + "\n";
        await _pipe.WriteAsync(Encoding.UTF8.GetBytes(request), cancel);
        return await _reader!.ReadLineAsync(cancel) ?? throw new IOException("Herdr closed the connection");
    }

    private void Disconnect()
    {
        _pipe?.Dispose();
        _pipe = null;
        _reader = null;
    }
}
