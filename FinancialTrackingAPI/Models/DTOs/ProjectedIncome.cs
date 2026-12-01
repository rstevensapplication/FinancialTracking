using System.ComponentModel.DataAnnotations;

namespace FinancialTrackingAPI.Models.DTOs
{
    public class ProjectedIncome
    {
        public Guid Id { get; set; }

        [Required]
        public string Name { get; set; }

        [Required, Range(typeof(decimal), "0.01", "79228162514264337593543950335")]
        public decimal Amount { get; set; }

        [Required]
        public Guid ResourceId { get; set; }
    }
}
