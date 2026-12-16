using HikeConnect.Core.Interfaces;

namespace HikeConnect.Api.BackgroundServices
{
    /// <summary>
    /// Периодически применяет автоматические переходы статусов походов (Р7 табл. 2, Р8 3.2).
    /// </summary>
    public class TripLifecycleWorker : BackgroundService
    {
        private static readonly TimeSpan Interval = TimeSpan.FromMinutes(5);

        private readonly IServiceProvider _serviceProvider;
        private readonly ILogger<TripLifecycleWorker> _logger;

        public TripLifecycleWorker(IServiceProvider serviceProvider, ILogger<TripLifecycleWorker> logger)
        {
            _serviceProvider = serviceProvider;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    using var scope = _serviceProvider.CreateScope();
                    var tripService = scope.ServiceProvider.GetRequiredService<ITripService>();
                    var changed = await tripService.ApplyAutomaticTransitionsAsync(stoppingToken);

                    if (changed > 0)
                        _logger.LogInformation("Trip lifecycle: updated statuses for {Count} trips.", changed);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Trip lifecycle worker iteration failed.");
                }

                try
                {
                    await Task.Delay(Interval, stoppingToken);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
            }
        }
    }
}
