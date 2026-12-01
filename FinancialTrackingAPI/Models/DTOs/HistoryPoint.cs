namespace FinancialTrackingAPI.Models.DTOs
{
    public class HistoryPoint
    {
        public DateOnly Date { get; set; }

        public decimal Amount { get; set; }
    }
}
