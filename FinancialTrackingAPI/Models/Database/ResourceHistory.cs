namespace FinancialTrackingAPI.Models.Database
{
    public class ResourceHistory
    {
        public Guid Id { get; set; }
        public Guid ResourceId { get; set; }
        public DateTime CheckinDate { get; set; } = DateTime.Now; //local time is more helpful than utc
        public long AmountCents { get; set; }

        public Resource Resource { get; set; }
    }
}
