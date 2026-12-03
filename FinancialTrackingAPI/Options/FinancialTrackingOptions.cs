using FinancialTrackingAPI.Models;

namespace FinancialTrackingAPI.Options
{
    public class FinancialTrackingOptions
    {
        public int DefaultHistoryMonths { get; set; }
        public Dictionary<BudgetCategory, List<string>> DefaultCategoryNames { get; set; } = [];
        public TimeSpan ExpectedNamesHistorySpan { get; set; }
        public int SuggestedExpenseWindowMonths { get; set; }
        public decimal SuggestedExpenseMultiplier { get; set; }
        public decimal SuggestedMinimumEmergencyPercent { get; set; }
    }
}
