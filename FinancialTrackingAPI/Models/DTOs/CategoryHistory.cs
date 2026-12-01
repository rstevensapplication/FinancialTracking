namespace FinancialTrackingAPI.Models.DTOs
{
    public class CategoryHistory
    {
        public BudgetCategory Category { get; set; }

        /// <summary>
        /// Expenditures: monthly expected totals, from the projection date to the end of the range.
        /// Resources: starts at the total balance as of the projection date, then changes each month by projected income minus expected expenditures.
        /// </summary>
        public List<HistoryPoint> Projected { get; set; } = [];

        /// <summary>
        /// Expenditures: monthly actual totals, from the start of the range to the earlier of today and the end of the range.
        /// Resources: one point per check-in in the range, the sum of each resource's latest balance at that time.
        /// </summary>
        public List<HistoryPoint> Actual { get; set; } = [];

        /// <summary>
        /// The Actual line split out by subcategory (for resources, by resource name). The lines sum to Actual.
        /// </summary>
        public List<SubcategoryHistory> ActualBySubcategory { get; set; } = [];
    }
}
