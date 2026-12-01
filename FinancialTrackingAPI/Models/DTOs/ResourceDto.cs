using System.ComponentModel.DataAnnotations;

namespace FinancialTrackingAPI.Models.DTOs
{
    public class ResourceDto
    {
        public Guid Id { get; set; }
        
        [Required]
        public string Name { get; set; }


        [Required, Range(typeof(decimal), "0", "79228162514264337593543950335")]
        public decimal Income { get; set; }

        [Required, Range(1, 365)]
        public int CheckInDays { get; set; }
    }
}
