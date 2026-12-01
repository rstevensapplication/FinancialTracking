namespace FinancialTrackingAPI.Models.DTOs
{
    public class SubcategoryHistory
    {
        public string Subcategory { get; set; }

        public List<HistoryPoint> Actual { get; set; } = [];
    }
}
