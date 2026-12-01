namespace FinancialTrackingAPI.Models.Database
{
    public class Resource
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public string Name { get; set; }
        public decimal Income { get; set; }
        public int CheckInDays { get; set; }

        public ICollection<ResourceHistory> ResourceHistory { get; set; } = new HashSet<ResourceHistory>();
    }
}
