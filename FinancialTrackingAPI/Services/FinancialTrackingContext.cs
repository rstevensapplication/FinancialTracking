using FinancialTrackingAPI.Interfaces;
using FinancialTrackingAPI.Models.Database;
using Microsoft.EntityFrameworkCore;

namespace FinancialTrackingAPI.Services
{
    public class FinancialTrackingContext : DbContext, IFinancialTrackingContext
    {
        public FinancialTrackingContext(DbContextOptions<FinancialTrackingContext> options) : base(options)
        {
        }

        public DbSet<User> Users { get; set; }
        public DbSet<Resource> Resources { get; set; }
        public DbSet<ResourceHistory> ResourceHistory { get; set; }
        public DbSet<BudgetedExpense> Budget { get; set; }
        public DbSet<Expense> Expenses { get; set; }

        protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
            => configurationBuilder.Properties<Enum>().HaveConversion<string>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<User>().HasIndex(u => u.Username).IsUnique();
            modelBuilder.Entity<User>().Property(u => u.CreationDateUTC)
                .HasConversion(v => v, v => DateTime.SpecifyKind(v, DateTimeKind.Utc));
            modelBuilder.Entity<ResourceHistory>().Property(h => h.CheckinDate)
                .HasConversion(v => v, v => DateTime.SpecifyKind(v, DateTimeKind.Local));
            modelBuilder.Entity<Expense>()
                .HasOne(e => e.BudgetedExpense).WithMany(b => b.Expenses)
                .HasForeignKey(e => e.BudgetedExpenseId)
                .OnDelete(DeleteBehavior.SetNull);
        }
    }
}
