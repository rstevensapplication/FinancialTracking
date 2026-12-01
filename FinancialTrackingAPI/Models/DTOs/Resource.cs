using System.ComponentModel.DataAnnotations;

namespace FinancialTrackingAPI.Models.DTOs
{
    public class Resource
    {
        public Guid Id { get; set; }
        
        [Required]
        public string Name { get; set; }
        
        [Required, Range(1, 365)]
        public int CheckInDays { get; set; }
    }
}
