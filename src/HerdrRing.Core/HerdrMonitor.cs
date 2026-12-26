namespace HerdrRing.Core;

/// <summary>Polls Herdr every second and raises Changed only when the view differs.</summary>
public sealed class HerdrMonitor(HerdrClient client, TimeSpan? interval = null) : IDisposable
{
    private readonly CancellationTokenSource _stop = new();
    private volatile RingView _view = RingView.Offline;

    public event Action<RingView>? Changed;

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
                    try
                    {
                        view = RingView.From(await client.GetAgentsAsync(_stop.Token));
                    }
                    catch (HerdrUnavailableException)
                    {
                        view = RingView.Offline;
                    }

                    if (view != _view)
                    {
                        _view = view;
                        this.Changed?.Invoke(view);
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
