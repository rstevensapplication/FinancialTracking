namespace FinancialTrackingAPI.Models.Database
{
    public class BudgetedExpense
    {
        public Guid Id { get; set; }
        public BudgetCategory Category { get; set; }
        public string Name { get; set; }
        public long AmountCents { get; set; }
        public int? AutomaticApplicationDay { get; set; }
        public DateOnly? AutomaticApplicationStart { get; set; }

        public ICollection<Expense> Expenses { get; set; } = new HashSet<Expense>();
    }
}
