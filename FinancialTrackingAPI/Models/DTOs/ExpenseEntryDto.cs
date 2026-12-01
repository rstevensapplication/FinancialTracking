using System.ComponentModel.DataAnnotations;

namespace FinancialTrackingAPI.Models.DTOs
{
    public class ExpenseEntryDto
    {
        public Guid Id { get; set; }

        [Required, AllowedValues(BudgetCategory.Bill, BudgetCategory.Subscription, BudgetCategory.Emergency)]
        public BudgetCategory? Category { get; set; }

        [Required]
        public string? Name { get; set; }

        [Required]
        public string? Description { get; set; }

        [Required]
        public decimal? Amount { get; set; }

        public DateOnly EntryDate { get; set; } = DateOnly.FromDateTime(DateTime.Now);
    }
}
