using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using ShowService.Data;
using ShowService.Domain;
using ShowService.Entities;

namespace ShowService.BackgroundServices;

public sealed class ExpiredHoldCleanupService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ShowOptions _options;
    private readonly ILogger<ExpiredHoldCleanupService> _logger;

    public ExpiredHoldCleanupService(IServiceScopeFactory scopeFactory, IOptions<ShowOptions> options, ILogger<ExpiredHoldCleanupService> logger)
    {
        _scopeFactory = scopeFactory;
        _options = options.Value;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var interval = TimeSpan.FromSeconds(Math.Max(5, _options.CleanupIntervalSeconds));
        _logger.LogInformation("Expired hold cleanup worker started (interval {IntervalSeconds}s)", interval.TotalSeconds);

        using var timer = new PeriodicTimer(interval);
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await ReleaseExpiredHoldsAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Expired hold cleanup cycle failed; will retry on next tick");
            }
        }
    }

    private async Task ReleaseExpiredHoldsAsync(CancellationToken ct)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ShowDbContext>();
        var now = DateTime.UtcNow;

        var released = await db.ShowSeats
            .Where(s => s.Status == SeatStatus.Held && s.HoldExpiresAt != null && s.HoldExpiresAt <= now)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(s => s.Status, SeatStatus.Available)
                .SetProperty(s => s.HoldToken, (Guid?)null)
                .SetProperty(s => s.HoldExpiresAt, (DateTime?)null), ct);

        if (released > 0)
        {
            _logger.LogInformation("Cleanup released {ReleasedCount} expired seat hold(s)", released);
        }
    }
}
