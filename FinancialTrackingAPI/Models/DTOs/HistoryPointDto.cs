namespace FinancialTrackingAPI.Models.DTOs
{
    public class HistoryPointDto
    {
        public DateOnly Date { get; set; }

        public decimal? Amount { get; set; }
    }
}
