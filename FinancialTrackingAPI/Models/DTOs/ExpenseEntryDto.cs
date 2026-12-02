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

        [Required, MaxPrecision(2), Range(typeof(decimal), "-92233720368547758", "92233720368547758")] 
        //smaller than decimal.max value so it can be stored as a long; still ridiculously large anyway
        //negatives allowed for line item level detail if desired - unlikely to be needed w/o receipt OCR
        public decimal? Amount { get; set; }

        public virtual DateOnly? EntryDate { get; set; }
    }
    public class UpdateExpenseEntryDto : ExpenseEntryDto
    {
        [Required]
        public override DateOnly? EntryDate { get; set; }
    }
}
