using System.ComponentModel.DataAnnotations;

namespace FinancialTrackingAPI.Models.DTOs
{
    public class ResourceStateDto : ResourceDto
    {
        public DateTime? LastCheckin { get; set; }
        public decimal? Amount { get; set; }
    }
}
