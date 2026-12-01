namespace FinancialTrackingAPI.Models.Database
{
    public class ResourceHistory
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public Guid ResourceId { get; set; }
        public DateTime CheckinDate { get; set; } = DateTime.Now; //local time is more helpful than utc
        public decimal Amount { get; set; }

        public Resource Resource { get; set; }
    }
}
