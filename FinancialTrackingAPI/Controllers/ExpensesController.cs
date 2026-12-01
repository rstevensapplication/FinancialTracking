using FinancialTrackingAPI.Interfaces;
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
    public class ExpensesController : ControllerBase
    {
        private readonly IExpenseHandler _expenseHandler;
        public ExpensesController(IExpenseHandler expenseHandler)
        {
            _expenseHandler = expenseHandler;
        }

        [HttpGet("Search")]
        [ProducesResponseType<List<ExpenseEntryDto>>(StatusCodes.Status200OK)]
        [ProducesResponseType<ModelValidationResult>(StatusCodes.Status400BadRequest, Description = "Invalid or no search values provided")]
        public async Task<IActionResult> SearchAsync(
            [FromQuery] Guid? id,
            [FromQuery] DateOnly? start,
            [FromQuery] DateOnly? end, 
            [FromQuery, AllowedValues(BudgetCategory.Bill, BudgetCategory.Emergency, BudgetCategory.Subscription)] BudgetCategory? category,
            [FromQuery] string? name,
            CancellationToken cancellationToken)
        {
            if (id == null && start == null && end == null && category == null && name == null)
                return BadRequest(new ModelValidationResult(string.Empty, "At least one search criteria must be provided"));
            if (start != null && end != null && start > end)
                return BadRequest(new ModelValidationResult(nameof(start), "start date cannot be after end"));

            await _expenseHandler.ApplyAutomaticExpensesAsync(cancellationToken);
            return Ok(await _expenseHandler.SearchAsync(id, start, end, category, name, cancellationToken));
        }

        [HttpPost]
        [ProducesResponseType<List<ExpenseEntryDto>>(StatusCodes.Status200OK)]
        [ProducesResponseType<ModelValidationResult>(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> BulkAddAsync([FromBody, Required, MinLength(1)] List<ExpenseEntryDto> entries, CancellationToken cancellationToken)
            => Ok(await _expenseHandler.BulkAddAsync(entries, cancellationToken));

        [HttpPut]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType<ModelValidationResult>(StatusCodes.Status400BadRequest, Description = "Invalid payload")]
        [ProducesResponseType(StatusCodes.Status404NotFound, Description = "Unable to find specified entry")]
        public async Task<IActionResult> UpdateAsync([Required, FromBody] ExpenseEntryDto entry, CancellationToken cancellationToken)
        {
            if (!await _expenseHandler.ExistsAsync(entry.Id, cancellationToken))
                return NotFound();
            await _expenseHandler.UpdateAsync(entry, cancellationToken);
            return Ok();
        }

        [HttpDelete("{id}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound, Description = "Unable to find specified entry")]
        public async Task<IActionResult> DeleteAsync([Required, FromRoute] Guid id, CancellationToken cancellationToken)
        {
            if (!await _expenseHandler.ExistsAsync(id, cancellationToken))
                return NotFound();
            await _expenseHandler.DeleteAsync(id, cancellationToken);
            return Ok();
        }
    }
}
