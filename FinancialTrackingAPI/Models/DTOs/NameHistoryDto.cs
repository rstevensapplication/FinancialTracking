namespace FinancialTrackingAPI.Models.DTOs
{
    public class NameHistoryDto
    {
        public string Name { get; set; }

        public List<HistoryPointDto> Actual { get; set; } = [];
    }
}
