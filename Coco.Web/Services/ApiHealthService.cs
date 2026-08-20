using Coco.Contracts.Models;
using Timer = System.Timers.Timer;

namespace Coco.Web.Services;

public class ApiHealthService : IAsyncDisposable
{
    private readonly CocoApiService _apiService;
    private readonly Timer          _timer;
    private readonly TimeSpan       _checkInterval = TimeSpan.FromSeconds(60);

    public event Action? OnStatusChanged;

    private bool _isHealthy;
    public bool IsHealthy
    {
        get => _isHealthy;
        private set
        {
            if (value != _isHealthy)
            {
                _isHealthy = value;
                RaiseStatusChanged();
            }
        }
    }

    public HealthResponse? LastResponse { get; private set; }

    private readonly CancellationTokenSource _cts = new();

    public ApiHealthService(CocoApiService apiService)
    {
        _apiService = apiService;

        _timer           =  new Timer(_checkInterval.TotalMilliseconds);
        _timer.Elapsed   += async (_, _) => await CheckHealthAsync();
        _timer.AutoReset =  true;
        _timer.Start();
        
        _ = Task.Run(async () =>
        {
            try
            {
                await Task.Delay(1000, _cts.Token);
                await CheckHealthAsync();
            }
            catch (OperationCanceledException)
            {
            }
        });

    }

    public async Task CheckHealthAsync()
    {
        try
        {
            var result = await _apiService.CheckHealthAsync();
            LastResponse = result;
            IsHealthy    = result.Success;
        }
        catch
        {
            IsHealthy = false;
        }
        finally
        {
            RaiseStatusChanged();
        }
    }

    private void RaiseStatusChanged()
    {
        // fire the event on a thread-pool thread, but
        // safely (so exceptions don’t silently kill it)
        Task.Run(() => OnStatusChanged?.Invoke());
    }

    public async ValueTask DisposeAsync()
    {
        _cts.Cancel();
        _cts.Dispose();
        _timer.Stop();
        _timer.Dispose();
        
        await Task.CompletedTask;
    }
}