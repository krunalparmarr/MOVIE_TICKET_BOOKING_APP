using BookingService.Services;
using Microsoft.Extensions.Options;

namespace BookingService.BackgroundServices;

public sealed class BookingLifecycleWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly BookingOptions _options;
    private readonly ILogger<BookingLifecycleWorker> _logger;

    public BookingLifecycleWorker(IServiceScopeFactory scopeFactory, IOptions<BookingOptions> options, ILogger<BookingLifecycleWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _options = options.Value;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var interval = TimeSpan.FromSeconds(Math.Max(5, _options.MaintenanceIntervalSeconds));
        _logger.LogInformation("Booking lifecycle worker started (interval {IntervalSeconds}s)", interval.TotalSeconds);

        using var timer = new PeriodicTimer(interval);
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var manager = scope.ServiceProvider.GetRequiredService<BookingManager>();
                await manager.RunMaintenanceAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Booking maintenance cycle failed; will retry on next tick");
            }
        }
    }
}
