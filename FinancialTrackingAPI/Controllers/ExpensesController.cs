using FinancialTrackingAPI.Models;
using FinancialTrackingAPI.Models.DTOs;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using System.ComponentModel.DataAnnotations;

namespace FinancialTrackingAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ExpendituresController : ControllerBase
    {
        [HttpGet("Search")]
        [ProducesResponseType<List<ExpenditureEntry>>(StatusCodes.Status200OK)]
        [ProducesResponseType<ModelValidationResult>(StatusCodes.Status400BadRequest, Description = "Invalid or no search values provided")]
        public Task<IActionResult> SearchAsync(
            [FromQuery] Guid? id,
            [FromQuery] DateOnly? rangeStart,
            [FromQuery] DateOnly? rangeEnd, 
            [FromQuery, AllowedValues(BudgetCategory.Bill, BudgetCategory.Emergency, BudgetCategory.Subscription)] BudgetCategory? category, string? subCategory) => throw new NotImplementedException();

        [HttpPost]
        [ProducesResponseType<List<ExpenditureEntry>>(StatusCodes.Status200OK)]
        [ProducesResponseType<ModelValidationResult>(StatusCodes.Status400BadRequest)]
        public Task<IActionResult> BulkAddAsync([FromBody, Required, MinLength(1)] List<ExpenditureEntry> entries) => throw new NotImplementedException();

        [HttpPut]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType<ModelValidationResult>(StatusCodes.Status400BadRequest, Description = "Invalid payload")]
        [ProducesResponseType(StatusCodes.Status404NotFound, Description = "Unable to find specified entry")]
        public Task<IActionResult> UpdateAsync([Required, FromBody] ExpenditureEntry entry) => throw new NotImplementedException();

        [HttpDelete("{id}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound, Description = "Unable to find specified entry")]
        public Task<IActionResult> DeleteAsync([Required, FromRoute] Guid id) => throw new NotImplementedException();
    }
}
