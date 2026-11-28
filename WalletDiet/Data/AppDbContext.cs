using Microsoft.EntityFrameworkCore;
using WalletDiet.Models;

namespace WalletDiet.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) 
        { 
        }

        public DbSet<User> Users { get; set; }
        public DbSet<PasswordResetToken> PasswordResetTokens { get; set; }
        public DbSet<Budget> Budgets { get; set; }
        public DbSet<Expense> Expenses { get; set; }
        public DbSet<BalanceTransaction> BalanceTransactions { get; set; }
        public DbSet<BudgetSlip> BudgetSlips { get; set; }
        public DbSet<BudgetSlipCategory> BudgetSlipCategories { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<User>()
                .HasIndex(u => u.Email)
                .IsUnique();
            modelBuilder.Entity<User>()
                .Property(u => u.Username)
                .IsRequired();
            modelBuilder.Entity<BudgetSlip>()
                .HasOne(bs => bs.Budget)
                .WithOne(b => b.BudgetSlip)
                .HasForeignKey<BudgetSlip>(bs => bs.BudgetId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
