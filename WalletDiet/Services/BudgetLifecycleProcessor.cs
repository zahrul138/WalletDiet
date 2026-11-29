using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using WalletDiet.Data;
using WalletDiet.Models;

namespace WalletDiet.Services
{
    public class BudgetLifecycleProcessor
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<BudgetLifecycleProcessor> _logger;

        private readonly SemaphoreSlim _semaphore = new(1, 1);

        public BudgetLifecycleProcessor(
            IServiceScopeFactory scopeFactory,
            ILogger<BudgetLifecycleProcessor> logger)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        public async Task ProcessAllUsersAsync(CancellationToken cancellationToken)
        {
            await _semaphore.WaitAsync(cancellationToken);

            try
            {
                using var scope = _scopeFactory.CreateScope();

                var context = scope.ServiceProvider
                    .GetRequiredService<AppDbContext>();

                var userIds = await context.Budgets
                    .Where(b => b.Status == "Active" || b.Status == "Upcoming")
                    .Select(b => b.UserId)
                    .Distinct()
                    .ToListAsync(cancellationToken);

                foreach (var userId in userIds)
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    try
                    {
                        using var userScope = _scopeFactory.CreateScope();

                        var userContext = userScope.ServiceProvider
                            .GetRequiredService<AppDbContext>();

                        await ProcessUserBudgetsAsync(
                            userContext,
                            userId,
                            GetIndonesiaDate(),
                            cancellationToken);
                    }
                    catch (OperationCanceledException)
                        when (cancellationToken.IsCancellationRequested)
                    {
                        throw;
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(
                            ex,
                            "Failed to process budgets for User ID {UserId}",
                            userId);
                    }
                }
            }
            catch (OperationCanceledException)
                when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to process all user budgets.");
            }
            finally
            {
                _semaphore.Release();
            }
        }

        public async Task ProcessUserAsync(
            int userId,
            CancellationToken cancellationToken)
        {
            await _semaphore.WaitAsync(cancellationToken);

            try
            {
                using var scope = _scopeFactory.CreateScope();

                var context = scope.ServiceProvider
                    .GetRequiredService<AppDbContext>();

                await ProcessUserBudgetsAsync(
                    context,
                    userId,
                    GetIndonesiaDate(),
                    cancellationToken);
            }
            catch (OperationCanceledException)
                when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Failed to process budgets for User ID {UserId}",
                    userId);
            }
            finally
            {
                _semaphore.Release();
            }
        }

        private async Task ProcessUserBudgetsAsync(
            AppDbContext context,
            int userId,
            DateTime today,
            CancellationToken cancellationToken)
        {
            var budgets = await context.Budgets
                .Where(b =>
                    b.UserId == userId &&
                    (b.Status == "Active" || b.Status == "Upcoming"))
                .OrderBy(b => b.StartDate)
                .ThenBy(b => b.TargetDate)
                .ThenBy(b => b.Id)
                .ToListAsync(cancellationToken);

            if (budgets.Count == 0)
                return;

            // Check for invalid budget dates.
            if (budgets.Any(b => b.StartDate.Date > b.TargetDate.Date))
            {
                _logger.LogWarning(
                    "Invalid budget dates detected for User ID {UserId}.",
                    userId);

                return;
            }

            // Only one Active budget is allowed.
            var activeBudgets = budgets
                .Where(b => b.Status == "Active")
                .ToList();

            if (activeBudgets.Count > 1)
            {
                _logger.LogWarning(
                    "Multiple Active budgets detected for User ID {UserId}.",
                    userId);

                return;
            }

            // Check overlaps between Active and Upcoming budgets.
            for (int i = 0; i < budgets.Count; i++)
            {
                for (int j = i + 1; j < budgets.Count; j++)
                {
                    bool isOverlapping =
                        budgets[i].StartDate.Date <= budgets[j].TargetDate.Date &&
                        budgets[i].TargetDate.Date >= budgets[j].StartDate.Date;

                    if (isOverlapping)
                    {
                        _logger.LogWarning(
                            "Overlapping budgets detected for User ID {UserId}.",
                            userId);

                        return;
                    }
                }
            }

            // Complete expired Active budget.
            var activeBudget = activeBudgets.FirstOrDefault();

            if (activeBudget != null &&
                activeBudget.TargetDate.Date < today)
            {
                await CompleteBudgetAsync(
                    context,
                    activeBudget,
                    cancellationToken);
            }

            // Complete expired Upcoming budgets.
            var expiredUpcomingBudgets = budgets
                .Where(b =>
                    b.Status == "Upcoming" &&
                    b.TargetDate.Date < today)
                .ToList();

            foreach (var budget in expiredUpcomingBudgets)
            {
                await CompleteBudgetAsync(
                    context,
                    budget,
                    cancellationToken);
            }

            // Activate the earliest eligible Upcoming budget.
            bool hasActiveBudget = budgets.Any(
                b => b.Status == "Active");

            if (!hasActiveBudget)
            {
                var upcomingBudget = budgets
                    .Where(b =>
                        b.Status == "Upcoming" &&
                        b.StartDate.Date <= today &&
                        b.TargetDate.Date >= today)
                    .OrderBy(b => b.StartDate)
                    .ThenBy(b => b.Id)
                    .FirstOrDefault();

                if (upcomingBudget != null)
                {
                    upcomingBudget.Status = "Active";

                    _logger.LogInformation(
                        "Budget ID {BudgetId} activated for User ID {UserId}.",
                        upcomingBudget.Id,
                        userId);
                }
            }

            await context.SaveChangesAsync(cancellationToken);
        }

        private static DateTime GetIndonesiaDate()
        {
            return TimeZoneInfo.ConvertTimeBySystemTimeZoneId(
                DateTime.UtcNow,
                "SE Asia Standard Time").Date;
        }

        private async Task CompleteBudgetAsync(
            AppDbContext context,
            Budget budget,
            CancellationToken cancellationToken)
        {
            decimal totalAdded = await context.BalanceTransactions
                .Where(t =>
                    t.BudgetId == budget.Id &&
                    t.Type == BalanceTransactionType.Add)
                .SumAsync(t => t.Amount, cancellationToken);

            decimal totalRemoved = await context.BalanceTransactions
                .Where(t =>
                    t.BudgetId == budget.Id &&
                    t.Type == BalanceTransactionType.Remove)
                .SumAsync(t => t.Amount, cancellationToken);

            decimal totalExpenses = await context.Expenses
                .Where(e => e.BudgetId == budget.Id)
                .SumAsync(e => e.Amount, cancellationToken);

            decimal finalBalance =
                budget.InitialBalance +
                totalAdded -
                totalRemoved -
                totalExpenses;

            bool slipExists = await context.BudgetSlips
                .AnyAsync(
                    s => s.BudgetId == budget.Id,
                    cancellationToken);

            var completedAt = DateTime.Now;

            if (!slipExists)
            {
                var categories = await context.Expenses
                    .Where(e => e.BudgetId == budget.Id)
                    .GroupBy(e => e.Category)
                    .Select(g => new BudgetSlipCategory
                    {
                        Category = g.Key,
                        TotalAmount = g.Sum(e => e.Amount)
                    })
                    .ToListAsync(cancellationToken);

                var slip = new BudgetSlip
                {
                    BudgetId = budget.Id,
                    InitialBalance = budget.InitialBalance,
                    TotalAdded = totalAdded,
                    TotalRemoved = totalRemoved,
                    TotalExpenses = totalExpenses,
                    FinalBalance = finalBalance,
                    CompletedAt = completedAt,
                    Categories = categories
                };

                context.BudgetSlips.Add(slip);
            }

            budget.Status = "Completed";
            budget.CompletedAt = completedAt;

            _logger.LogInformation(
                "Budget ID {BudgetId} completed for User ID {UserId}.",
                budget.Id,
                budget.UserId);
        }
    }
}
