namespace FinancialTrackingAPI.Models.DTOs
{
    public class CategoryHistoryDto
    {
        public BudgetCategory Category { get; set; }

        /// <summary>
        /// Expenses: monthly expected totals, from the projection date to the end of the range.
        /// Resources: starts at the total balance as of the projection date, then changes each month by projected income minus expected expenses.
        /// </summary>
        public List<HistoryPointDto> Projected { get; set; } = [];

        /// <summary>
        /// Expenses: monthly actual totals, from the start of the range to the earlier of today and the end of the range.
        /// Resources: one point per check-in in the range, the sum of each resource's latest balance at that time.
        /// </summary>
        public List<HistoryPointDto> Actual { get; set; } = [];

        /// <summary>
        /// The Actual line split out by name (for resources, by resource name). The lines sum to Actual.
        /// </summary>
        public List<NameHistoryDto> ActualByName { get; set; } = [];
    }
}
