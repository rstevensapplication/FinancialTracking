namespace FinancialTrackingAPI.Models.Database
{
    public class Expense
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public BudgetCategory Category { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public decimal Amount { get; set; }
        public DateOnly EntryDate { get; set; } = DateOnly.FromDateTime(DateTime.Today); //not utc today; local time more helpful
    }
}
