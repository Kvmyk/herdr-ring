namespace HerdrRing.Core;

/// <summary>Polls Herdr every second and raises Changed only when the view differs.</summary>
public sealed class HerdrMonitor(HerdrClient client, TimeSpan? interval = null) : IDisposable
{
    private readonly CancellationTokenSource _stop = new();
    private readonly BlockedDetector _blocked = new();
    private volatile RingView _view = RingView.Offline;

    public event Action<RingView>? Changed;

    /// <summary>An agent has just become blocked.</summary>
    public event Action? AgentBlocked;

    public RingView View => _view;

    public void Start() => _ = Task.Run(this.RunAsync);

    public void Dispose() => _stop.Cancel();

    private async Task RunAsync()
    {
        using (client)
        {
            try
            {
                while (true)
                {
                    RingView view;
                    var newBlock = false;
                    try
                    {
                        var agents = await client.GetAgentsAsync(_stop.Token);
                        view = RingView.From(agents);
                        newBlock = _blocked.HasNewBlock(agents);
                    }
                    catch (HerdrUnavailableException)
                    {
                        view = RingView.Offline;
                        _blocked.Reset();
                    }

                    if (view != _view)
                    {
                        _view = view;
                        this.Changed?.Invoke(view);
                    }

                    if (newBlock)
                    {
                        this.AgentBlocked?.Invoke();
                    }

                    await Task.Delay(interval ?? TimeSpan.FromSeconds(1), _stop.Token);
                }
            }
            catch (OperationCanceledException)
            {
            }
        }
    }
}
