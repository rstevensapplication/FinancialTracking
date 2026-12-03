using FinancialTrackingAPI.Models;
using FinancialTrackingAPI.Options;
using Microsoft.Extensions.Configuration;

namespace FinancialTrackingAPITests
{
    public class AppSettingsTests
    {
        private static string FindApiAppSettings()
        {
            var dir = new DirectoryInfo(AppContext.BaseDirectory);
            while (dir != null)
            {
                var candidate = Path.Combine(dir.FullName, "FinancialTrackingAPI", "appsettings.json");
                if (File.Exists(candidate)) return candidate;
                dir = dir.Parent;
            }
            throw new FileNotFoundException("Unable to locate FinancialTrackingAPI/appsettings.json");
        }

        [Fact]
        public void FinancialTrackingSection_BindsToOptions()
        {
            var config = new ConfigurationBuilder().AddJsonFile(FindApiAppSettings()).Build();

            var options = config.GetSection("FinancialTracking").Get<FinancialTrackingOptions>();

            Assert.NotNull(options);
            Assert.Multiple(
                () => Assert.True(options.DefaultHistoryMonths > 0),
                () => Assert.True(options.ExpectedNamesHistorySpan > TimeSpan.Zero),
                () => Assert.True(options.SuggestedExpenseWindowMonths > 0),
                () => Assert.True(options.SuggestedExpenseMultiplier > 0),
                () => Assert.True(options.SuggestedMinimumEmergencyPercent >= 0),
                () => Assert.NotEmpty(options.DefaultCategoryNames),
                () => Assert.DoesNotContain(BudgetCategory.Resource, options.DefaultCategoryNames.Keys));
        }
    }
}
