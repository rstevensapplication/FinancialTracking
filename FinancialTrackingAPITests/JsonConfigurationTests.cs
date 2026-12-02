using FinancialTrackingAPI.Models;
using FinancialTrackingAPI.Models.DTOs;
using FinancialTrackingAPI.Options;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace FinancialTrackingAPITests
{
    public class JsonConfigurationTests
    {
        private static JsonSerializerOptions CreateOptions()
        {
            var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
            options.Converters.Add(new JsonStringEnumConverter());
            return options;
        }

        [Fact]
        public void Enums_SerializeByName()
        {
            var json = JsonSerializer.Serialize(new ExpenseEntryDto { Category = BudgetCategory.Bill }, CreateOptions());

            Assert.Contains("\"category\":\"Bill\"", json);
        }

        [Fact]
        public void Enums_DeserializeFromName()
        {
            var dto = JsonSerializer.Deserialize<ExpenseEntryDto>("{\"category\":\"Subscription\"}", CreateOptions());

            Assert.Equal(BudgetCategory.Subscription, dto!.Category);
        }
    }
}
