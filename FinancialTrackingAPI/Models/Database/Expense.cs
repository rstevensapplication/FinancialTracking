namespace FinancialTrackingAPI.Models.Database
{
    public class Expense
    {
        public Guid Id { get; set; }
        public Guid? BudgetedExpenseId { get; set; }
        public BudgetCategory Category { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public long AmountCents { get; set; }
        public DateOnly EntryDate { get; set; } = DateOnly.FromDateTime(DateTime.Today); //not utc today; local time more helpful

        //only used for applying automatic expenses
        public BudgetedExpense? BudgetedExpense { get; set; }
    }
}
