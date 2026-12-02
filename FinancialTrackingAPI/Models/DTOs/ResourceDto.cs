using System.ComponentModel.DataAnnotations;

namespace FinancialTrackingAPI.Models.DTOs
{
    public class ResourceDto
    {
        public Guid Id { get; set; }
        
        [Required]
        public string Name { get; set; }


        [Required, MaxPrecision(2), Range(typeof(decimal), "0", "92233720368547758")]
        public decimal Income { get; set; }

        [Required, Range(1, 365)]
        public int CheckInDays { get; set; }
    }
}
