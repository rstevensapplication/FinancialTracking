using System.ComponentModel.DataAnnotations;

namespace FinancialTrackingAPI.Models.DTOs
{
    public class ProjectedExpenseDto
    {
        public Guid Id { get; set; }

        [Required]
        public string Name { get; set; }

        [Required, AllowedValues(BudgetCategory.Bill, BudgetCategory.Subscription, BudgetCategory.Emergency)]
        public BudgetCategory? Category { get; set; }

        [Required, MaxPrecision(2), Range(typeof(decimal), "0.01", "92233720368547758")] //smaller than decimal.max value so it can be stored as a long; still ridiculously large anyway
        public decimal Amount { get; set; }

        [Range(1, 31)]
        public int? AutomaticApplicationDay { get; set; }

        public DateOnly? AutomaticApplicationStart { get; set; }

    }
}
