namespace FinancialTrackingAPI.Models.DTOs
{
    public class CategoryHistoryDto
    {
        public BudgetCategory Category { get; set; }

        public List<HistoryPointDto> Projected { get; set; } = [];
        public List<HistoryPointDto> Actual { get; set; } = [];
        public List<NameHistoryDto> ActualByName { get; set; } = [];
    }
}
