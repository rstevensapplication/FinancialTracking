using System.ComponentModel.DataAnnotations;

namespace FinancialTrackingAPI.Models.DTOs
{
    public class ResourceState : Resource
    {
        public DateTime LastCheckin { get; set; } = DateTime.Now;
        public decimal Amount { get; set; }
    }
}
