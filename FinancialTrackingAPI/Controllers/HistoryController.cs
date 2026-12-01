using FinancialTrackingAPI.Models.DTOs;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace FinancialTrackingAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class HistoryController : ControllerBase
    {
        /// <summary>
        /// Returns the projected and actual lines for every category, including resources.
        /// </summary>
        /// <param name="projectionDate">Where the projected lines start. Defaults to rangeStart.</param>
        /// <param name="rangeStart">Start of the graphed range.</param>
        /// <param name="rangeEnd">End of the graphed range.</param>
        [HttpGet]
        [ProducesResponseType<List<CategoryHistory>>(StatusCodes.Status200OK)]
        [ProducesResponseType<ModelValidationResult>(StatusCodes.Status400BadRequest, Description = "Invalid range, or projection date falls outside the range")]
        public Task<IActionResult> GetGraphAsync(
            [FromQuery] DateOnly? projectionDate,
            [FromQuery] DateOnly? rangeStart,
            [FromQuery] DateOnly? rangeEnd) => throw new NotImplementedException();
    }
}
