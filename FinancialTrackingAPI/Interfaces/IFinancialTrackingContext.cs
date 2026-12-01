using FinancialTrackingAPI.Models.Database;
using Microsoft.EntityFrameworkCore;

namespace FinancialTrackingAPI.Interfaces
{
    public interface IFinancialTrackingContext
    {
        DbSet<User> Users { get; set; }
        DbSet<Resource> Resources { get; set; }
        DbSet<ResourceHistory> ResourceHistory { get; set; }
        DbSet<BudgetedExpense> Budget { get; set; }
        DbSet<Expense> Expenses { get; set; }

        Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
    }
}
