namespace FinancialTrackingAPI.Models.Database
{
    public class Resource
    {
        public Guid Id { get; set; }
        public string Name { get; set; }
        public long IncomeCents { get; set; }
        public int CheckInDays { get; set; }

        public ICollection<ResourceHistory> ResourceHistory { get; set; } = new HashSet<ResourceHistory>();
    }
}
