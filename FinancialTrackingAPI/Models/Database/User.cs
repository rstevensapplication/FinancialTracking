namespace FinancialTrackingAPI.Models.Database
{
    public class User
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public DateTime CreationDateUTC { get; set; } = DateTime.UtcNow;
        public bool IsActive { get; set; } = true;
        public string Username { get; set; }
        public string PasswordHash { get; set; }
    }
}
