using System.ComponentModel.DataAnnotations;

namespace FinancialTrackingAPI.Models.DTOs
{
    public class ProjectedExpenditure
    {
        public Guid Id { get; set; }

        [Required]
        public string Name { get; set; }

        [Required, AllowedValues(BudgetCategory.Bill, BudgetCategory.Subscription, BudgetCategory.Emergency)]
        public BudgetCategory? Category { get; set; }

        [Required]
        public string Subcategory { get; set; }

        [Required, Range(typeof(decimal), "0.01", "79228162514264337593543950335")]
        public decimal Amount { get; set; }

        [Range(1, 31)]
        public int? AutomaticApplicationDay { get; set; }

    }
}
