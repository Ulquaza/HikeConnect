using HikeConnect.Core.Interfaces;

namespace HikeConnect.Api.BackgroundServices
{
    /// <summary>Фоновая доставка записей CRM-outbox в Twenty (Р8 1.4).</summary>
    public class CrmOutboxWorker : BackgroundService
    {
        private static readonly TimeSpan Interval = TimeSpan.FromSeconds(20);

        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<CrmOutboxWorker> _logger;

        public CrmOutboxWorker(IServiceScopeFactory scopeFactory, ILogger<CrmOutboxWorker> logger)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    using var scope = _scopeFactory.CreateScope();
                    var outboxService = scope.ServiceProvider.GetRequiredService<ICrmOutboxService>();
                    await outboxService.ProcessDueAsync(stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "CRM outbox worker iteration failed.");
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
