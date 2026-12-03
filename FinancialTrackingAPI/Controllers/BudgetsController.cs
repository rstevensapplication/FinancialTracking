using FinancialTrackingAPI.Interfaces;
using FinancialTrackingAPI.Models.Database;
using FinancialTrackingAPI.Models.DTOs;
using FinancialTrackingAPI.Options;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.Extensions.Options;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace FinancialTrackingAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class BudgetsController : ControllerBase
    {
        private readonly IBudgetHandler _budgetHandler;
        private readonly FinancialTrackingOptions _options;
        public BudgetsController(IBudgetHandler budgetHandler, IOptions<FinancialTrackingOptions> options) 
        { 
            _budgetHandler =  budgetHandler;
            _options = options.Value;
        }

        [HttpGet]
        [ProducesResponseType<List<ProjectedExpenseDto>>(StatusCodes.Status200OK)]
        public async Task<IActionResult> GetExpensesAsync(CancellationToken cancellationToken)
            => Ok(await _budgetHandler.GetAsync(cancellationToken));

        [HttpGet("Suggested")]
        [Description("Builds expenses using data on record. If no end is provided, analysis will end at the end of last month. if no start is provided, a 12 month window is used.")]
        [ProducesResponseType<List<ProjectedExpenseDto>>(StatusCodes.Status200OK)]
        [ProducesResponseType<ModelValidationResult>(StatusCodes.Status400BadRequest, Description = "Provided analysis range invalid")]
        public async Task<IActionResult> GetSuggestedExpensesAsync(DateOnly? start, DateOnly? end, CancellationToken cancellationToken)
        {
            var today = DateTime.Today;
            var thisMonth = new DateOnly(today.Year, today.Month, 1);
            if (end != null && end >= thisMonth.AddMonths(1)) return BadRequest(new ModelValidationResult(nameof(end), "End cannot be for a future month"));

            var actualEnd = end == null ? thisMonth.AddDays(-1) : new DateOnly(end.Value.Year, end.Value.Month, DateTime.DaysInMonth(end.Value.Year, end.Value.Month));
            if (start != null && start > actualEnd) return BadRequest(new ModelValidationResult(nameof(start), "Start cannot be after end"));

            var actualStart = start ?? actualEnd.AddMonths(1 - _options.SuggestedExpenseWindowMonths);
            actualStart = new DateOnly(actualStart.Year, actualStart.Month, 1);

            return Ok(await _budgetHandler.GetSuggestedAsync(actualStart, actualEnd, cancellationToken));
        }


        [HttpPost]
        [ProducesResponseType<Guid>(StatusCodes.Status200OK)]
        [ProducesResponseType<ModelValidationResult>(StatusCodes.Status400BadRequest, Description = "Provided payload fails model validation rules")]
        public async Task<IActionResult> AddExpenseAsync([FromBody, Required] ProjectedExpenseDto expense, CancellationToken cancellationToken)
        {
            if (expense.Category != Models.BudgetCategory.Subscription && expense.AutomaticApplicationDay != null)
                return BadRequest(new ModelValidationResult(nameof(expense.AutomaticApplicationDay), "Automatic application days only permitted for subscriptions"));
            return Ok(await _budgetHandler.AddAsync(expense, cancellationToken));
        }

        [HttpPut]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType<ModelValidationResult>(StatusCodes.Status400BadRequest, Description = "Provided payload fails model validation rules")]
        [ProducesResponseType(StatusCodes.Status404NotFound, Description = "Unable to find specified item")]
        public async Task<IActionResult> EditExpenseAsync([FromBody, Required] ProjectedExpenseDto expense, CancellationToken cancellationToken)
        {
            if (expense.Category != Models.BudgetCategory.Subscription && expense.AutomaticApplicationDay != null)
                return BadRequest(new ModelValidationResult(nameof(expense.AutomaticApplicationDay), "Automatic application days only permitted for subscriptions"));
            try { await _budgetHandler.UpdateAsync(expense, cancellationToken); }
            catch (KeyNotFoundException) { return NotFound(); }
            return Ok();
        }

        [HttpDelete("{id}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound, Description = "Unable to find specified item")]
        public async Task<IActionResult> DeleteExpenseAsync([FromRoute, Required] Guid id, CancellationToken cancellationToken)
        {
            try { await _budgetHandler.DeleteAsync(id, cancellationToken); }
            catch (KeyNotFoundException) { return NotFound(); }
            return Ok();
        }

    }
}
