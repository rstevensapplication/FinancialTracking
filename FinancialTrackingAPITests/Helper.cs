using FinancialTrackingAPI.Models;
using FinancialTrackingAPI.Options;
using System;
using System.Collections.Generic;
using System.Text;

namespace FinancialTrackingAPITests
{
    internal static class Helper
    {
        public static FinancialTrackingOptions GetDefaultTestOptions() => new()
        {
            DefaultCategoryNames = Enum.GetValues<BudgetCategory>().ToDictionary(key => key, key => new List<string>() { Guid.NewGuid().ToString(), Guid.NewGuid().ToString() }),
            DefaultHistoryMonths = 12,
            ExpectedNamesHistorySpan = TimeSpan.FromDays(90),
            SuggestedExpenseWindowMonths = 12,
            SuggestedExpenseMultiplier = 1.2M,
            SuggestedMinimumEmergencyPercent = 0.2M
        };
    }
}
