using FinancialTrackingAPI.Models.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace FinancialTrackingAPI.Interfaces
{
    public interface IFinancialTrackingContext
    {
        DatabaseFacade Database { get; }

        DbSet<User> Users { get; set; }
        DbSet<Resource> Resources { get; set; }
        DbSet<ResourceHistory> ResourceHistory { get; set; }
        DbSet<BudgetedExpense> Budget { get; set; }
        DbSet<Expense> Expenses { get; set; }

        Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
    }
}
