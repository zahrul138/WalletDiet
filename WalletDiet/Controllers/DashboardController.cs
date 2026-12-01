using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using WalletDiet.Data;
using WalletDiet.Models;
using WalletDiet.Services;
using WalletDiet.ViewModels;

namespace WalletDiet.Controllers
{
    [Authorize]
    public class DashboardController : Controller
    {
        private readonly AppDbContext _context;
        private readonly BudgetLifecycleProcessor _lifecycleProcessor;

        public DashboardController(AppDbContext context, BudgetLifecycleProcessor lifecycleProcessor)
        {
            _context = context;
            _lifecycleProcessor = lifecycleProcessor;
        }

        [HttpGet]
        public async Task<IActionResult> Dashboard()
        {
            var userIdValue = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(userIdValue, out var userId))
            {
                return Unauthorized();
            }

            await _lifecycleProcessor.ProcessUserAsync(
                userId,
                HttpContext.RequestAborted);

            var budget = await _context.Budgets.FirstOrDefaultAsync(b => b.UserId == userId && b.Status == "Active");
            if (budget == null)
            {
                return View(new DashboardViewModel());
            }

            var expenses = await _context.Expenses
                .Where(e => e.BudgetId == budget.Id)
                .OrderByDescending(e => e.CreatedAt)
                .ToListAsync();

            var balanceTransactions = await _context.BalanceTransactions
                .Where(t => t.BudgetId == budget.Id)
                .ToListAsync();

            var totalAdded = balanceTransactions
                .Where(t => t.Type == BalanceTransactionType.Add)
                .Sum(t => t.Amount);

            var totalRemoved = balanceTransactions
                .Where(t => t.Type == BalanceTransactionType.Remove)
                .Sum(t => t.Amount);

            var totalExpense = expenses.Sum(e => e.Amount);

            var totalBalance = budget.InitialBalance
                + totalAdded
                - totalRemoved
                - totalExpense;

            var budgetUsage = budget.InitialBalance > 0
                ? (totalExpense / budget.InitialBalance) * 100 
                : 0;

            var today = TimeZoneInfo.ConvertTimeBySystemTimeZoneId(
                 DateTime.UtcNow,
                 "SE Asia Standard Time").Date;

            var remainingDays = Math.Max(
                1,
                (budget.TargetDate.Date - today).Days + 1
            );

            var dailySpent = expenses
                .Where(e => e.CreatedAt.Date == today)
                .Sum(e => e.Amount);

            decimal dailyAllowance;

            if (budget.AllowanceMode == "Custom")
            {
                var customAllowance = budget.CustomDailyAllowance ?? 0;

                var elapsedDays = Math.Max(
                    0,
                    (today - budget.StartDate.Date).Days
                );

                var previousSpent = expenses
                    .Where(e => e.CreatedAt.Date >= budget.StartDate.Date &&
                                e.CreatedAt.Date < today)
                    .Sum(e => e.Amount);

                var carryForward = (customAllowance * elapsedDays) - previousSpent;

                dailyAllowance = customAllowance + carryForward;
            }
            else
            {
                var totalBudgetDays = Math.Max(
                    1,
                    (budget.TargetDate.Date - budget.StartDate.Date).Days + 1
                );

                var baseDailyAllowance = budget.InitialBalance / totalBudgetDays;

                var elapsedDays = Math.Max(
                    0,
                    (today - budget.StartDate.Date).Days
                );

                var previousSpent = expenses
                    .Where(e => e.CreatedAt.Date >= budget.StartDate.Date &&
                                e.CreatedAt.Date < today)
                    .Sum(e => e.Amount);

                decimal transactionAllowance = 0;

                foreach (var transaction in balanceTransactions)
                {
                    var transactionDate = transaction.CreatedAt.Date;

                    if (transactionDate < budget.StartDate.Date ||
                        transactionDate > today)
                    {
                        continue;
                    }

                    var transactionRemainingDays = Math.Max(
                        1,
                        (budget.TargetDate.Date - transactionDate).Days + 1
                    );

                    var transactionElapsedDays = (today - transactionDate).Days + 1;

                    var transactionAmount =
                        transaction.Type == BalanceTransactionType.Add
                            ? transaction.Amount
                            : -transaction.Amount;

                    transactionAllowance +=
                        (transactionAmount / transactionRemainingDays)
                        * transactionElapsedDays;
                }

                dailyAllowance =
                    (baseDailyAllowance * (elapsedDays + 1))
                    + transactionAllowance
                    - previousSpent;
            }

            var dailyRemaining = dailyAllowance - dailySpent;

            var viewModel = new DashboardViewModel
            {
                TotalBalance = totalBalance,
                TotalExpense = totalExpense,
                InitialBalance = budget.InitialBalance,
                StartDate = budget.StartDate,
                TargetDate = budget.TargetDate,
                RemainingDays = remainingDays,
                BudgetUsage = budgetUsage,
                DailyAllowance = dailyRemaining,
                DailySpent = dailySpent,
                DailyRemaining = dailyRemaining,
                Today = today,

                Expenses = expenses.Select(e => new ExpenseViewModel
                {
                    Id = e.Id,
                    Title = e.Title,
                    Category = e.Category,
                    Amount = e.Amount,
                    CreatedAt = e.CreatedAt,
                }).ToList()
            };

            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteExpense(int id, DateTime? returnDate)
        {
            var userIdValue = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(userIdValue, out var userId))
            {
                return Unauthorized();
            }

            await _lifecycleProcessor.ProcessUserAsync(
                userId,
                HttpContext.RequestAborted);

            var expense = await _context.Expenses
                .Include(e => e.Budget)
                .FirstOrDefaultAsync(e =>
                    e.Id == id &&
                    e.Budget.UserId == userId &&
                    e.Budget.Status == "Active");

            if (expense == null)
            {
                return NotFound();
            }

            _context.Expenses.Remove(expense);
            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "Expense deleted successfully!";

            if (returnDate.HasValue)
            {
                return RedirectToAction("DailyDetails", new { date = returnDate.Value });
            }

            return RedirectToAction("Dashboard");
        }

        [HttpGet]
        public async Task<IActionResult> DailyDetails(DateTime date)
        {
            var userIdValue = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(userIdValue, out var userId))
            {
                return Unauthorized();
            }

            await _lifecycleProcessor.ProcessUserAsync(
                userId,
                HttpContext.RequestAborted);

            var budget = await _context.Budgets.FirstOrDefaultAsync(b => b.UserId == userId && b.Status == "Active");
            if (budget == null)
            {
                return NotFound();
            }

            if (date.Date < budget.StartDate.Date || date.Date > budget.TargetDate.Date)
            {
                return NotFound();
            }

            var expenses = await _context.Expenses
                .Where(e => e.BudgetId == budget.Id && e.CreatedAt.Date == date.Date)
                .OrderByDescending(e => e.CreatedAt)
                .ToListAsync();

            var dailySpent = expenses.Sum(e => e.Amount);

            var remainingDays = Math.Max(
                1,
                (budget.TargetDate.Date - date.Date).Days + 1
            );

            var totalExpense = await _context.Expenses
                .Where(e => e.BudgetId == budget.Id &&
                            e.CreatedAt.Date <= date.Date)
                .SumAsync(e => (decimal?)e.Amount) ?? 0;

            var balanceTransactions = await _context.BalanceTransactions
                .Where(t => t.BudgetId == budget.Id &&
                            t.CreatedAt.Date <= date.Date)
                .ToListAsync();

            var totalAdded = balanceTransactions
                .Where(t => t.Type == BalanceTransactionType.Add)
                .Sum(t => t.Amount);

            var totalRemoved = balanceTransactions
                .Where(t => t.Type == BalanceTransactionType.Remove)
                .Sum(t => t.Amount);

            var totalBalance = budget.InitialBalance
                + totalAdded
                - totalRemoved
                - totalExpense;

            decimal dailyAllowance;

            if (budget.AllowanceMode == "Custom")
            {
                var customAllowance = budget.CustomDailyAllowance ?? 0;

                var elapsedDays = Math.Max(
                    0,
                    (date.Date - budget.StartDate.Date).Days
                );

                var previousSpent = await _context.Expenses
                    .Where(e => e.BudgetId == budget.Id &&
                                e.CreatedAt.Date >= budget.StartDate.Date &&
                                e.CreatedAt.Date < date.Date)
                    .SumAsync(e => (decimal?)e.Amount) ?? 0;

                var carryForward = (customAllowance * elapsedDays) - previousSpent;

                dailyAllowance = customAllowance + carryForward;
            }
            else
            {
                var totalBudgetDays = Math.Max(
                    1,
                    (budget.TargetDate.Date - budget.StartDate.Date).Days + 1
                );

                var baseDailyAllowance = budget.InitialBalance / totalBudgetDays;

                var elapsedDays = Math.Max(
                    0,
                    (date.Date - budget.StartDate.Date).Days
                );

                var previousSpent = await _context.Expenses
                    .Where(e => e.BudgetId == budget.Id &&
                                e.CreatedAt.Date >= budget.StartDate.Date &&
                                e.CreatedAt.Date < date.Date)
                    .SumAsync(e => (decimal?)e.Amount) ?? 0;

                decimal transactionAllowance = 0;

                foreach (var transaction in balanceTransactions)
                {
                    var transactionDate = transaction.CreatedAt.Date;

                    if (transactionDate < budget.StartDate.Date ||
                        transactionDate > date.Date)
                    {
                        continue;
                    }

                    var transactionRemainingDays = Math.Max(
                        1,
                        (budget.TargetDate.Date - transactionDate).Days + 1
                    );

                    var transactionElapsedDays = (date.Date - transactionDate).Days + 1;

                    var transactionAmount =
                        transaction.Type == BalanceTransactionType.Add
                            ? transaction.Amount
                            : -transaction.Amount;

                    transactionAllowance +=
                        (transactionAmount / transactionRemainingDays)
                        * transactionElapsedDays;
                }

                dailyAllowance =
                    (baseDailyAllowance * (elapsedDays + 1))
                    + transactionAllowance
                    - previousSpent;
            }

            var dailyRemaining = dailyAllowance - dailySpent;

            var viewModel = new DailyDetailsViewModel
            {
                Date = date,
                DailyAllowance = dailyRemaining,
                DailySpent = dailySpent,
                DailyRemaining = dailyRemaining,

                Expenses = expenses.Select(e => new ExpenseViewModel
                {
                    Id = e.Id,
                    Title = e.Title,
                    Category = e.Category,
                    Amount = e.Amount,
                    CreatedAt = e.CreatedAt
                }).ToList()
            };

            return View(viewModel);
        }

/*-------------------------- Method Add Expense ------------------------------------------*/
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddExpense(AddExpenseViewModel model)
        {
            if (!ModelState.IsValid)
            {
                TempData["TitleError"] = ModelState["Title"]?.Errors.FirstOrDefault()?.ErrorMessage;
                TempData["AmountError"] = ModelState["Amount"]?.Errors.FirstOrDefault()?.ErrorMessage;
                TempData["CategoryError"] = ModelState["Category"]?.Errors.FirstOrDefault()?.ErrorMessage;

                return RedirectToAction("Dashboard", "Dashboard");
            }

            var userIdValue = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(userIdValue, out var userId))
            {
                return Unauthorized();
            }

            await _lifecycleProcessor.ProcessUserAsync(
                userId,
                HttpContext.RequestAborted);

            var budget = await _context.Budgets.FirstOrDefaultAsync(b => b.UserId == userId && b.Status == "Active");
            if (budget == null) 
            {
                TempData["ErrorMessage"] = "You don't have an active budget.";
                return RedirectToAction("Dashboard", "Dashboard");
            }

            var expense = new Expense()
            {
                BudgetId = budget.Id,
                Title = model.Title,
                Category = model.Category,  
                Amount = model.Amount,
            };

            _context.Expenses.Add(expense);
            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "Expense saved successfully!";
            return RedirectToAction("Dashboard", "Dashboard");
        }
    }
}
