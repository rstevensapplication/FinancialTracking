using FinancialTrackingAPI.Models.DTOs;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using System.ComponentModel.DataAnnotations;

namespace FinancialTrackingAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ReceiptsController : ControllerBase
    {
        [HttpPost("Parse")]
        [ProducesResponseType<List<ExpenditureEntry>>(StatusCodes.Status200OK)]
        [ProducesResponseType<ModelValidationResult>(StatusCodes.Status400BadRequest, Description = "Invalid payload or unable to interpret payload as image")]
        public Task<IActionResult> ParseImageAsync([FromForm, Required] IFormFile receiptImage) => throw new NotImplementedException();
    }
}
