
using Microsoft.Extensions.Hosting;

namespace WalletDiet.Services
{
    public class BudgetLifecycleService : BackgroundService
    {
        private readonly BudgetLifecycleProcessor _processor;
        private readonly ILogger<BudgetLifecycleService> _logger;

        public BudgetLifecycleService(
            BudgetLifecycleProcessor processor,
            ILogger<BudgetLifecycleService> logger)
        {
            _processor = processor;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(
            CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await _processor.ProcessAllUsersAsync(stoppingToken);
                }
                catch (OperationCanceledException)
                    when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogError(
                        ex,
                        "An error occurred while processing budget lifecycle.");
                }

                try
                {
                    await Task.Delay(
                        TimeSpan.FromMinutes(1),
                        stoppingToken);
                }
                catch (OperationCanceledException)
                    when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
            }
        }
    }
}
