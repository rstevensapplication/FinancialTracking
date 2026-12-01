namespace FinancialTrackingAPI.Models.Database
{
    public class BudgetedExpense
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public BudgetCategory Category { get; set; }
        public string Name { get; set; }
        public decimal Amount { get; set; }
        public int? AutomaticApplicationDay { get; set; }
    }
}
