using FinancialTrackingAPI.Interfaces;
using FinancialTrackingAPI.Models.Database;
using FinancialTrackingAPI.Models.DTOs;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using System.ComponentModel.DataAnnotations;

namespace FinancialTrackingAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class BudgetsController : ControllerBase
    {
        private readonly IBudgetHandler _budgetHandler;
        public BudgetsController(IBudgetHandler budgetHandler) 
        { 
            _budgetHandler =  budgetHandler; 
        }

        [HttpGet]
        [ProducesResponseType<List<ProjectedExpenseDto>>(StatusCodes.Status200OK)]
        public async Task<IActionResult> GetExpensesAsync(CancellationToken cancellationToken)
            => Ok(await _budgetHandler.GetAsync(cancellationToken));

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
            if (!await _budgetHandler.ExistsAsync(expense.Id, cancellationToken))
                return NotFound();
            await _budgetHandler.UpdateAsync(expense, cancellationToken);
            return Ok();
        }

        [HttpDelete("{id}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound, Description = "Unable to find specified item")]
        public async Task<IActionResult> DeleteExpenseAsync([FromRoute, Required] Guid id, CancellationToken cancellationToken)
        {
            if (!await _budgetHandler.ExistsAsync(id, cancellationToken))
                return NotFound();
            await _budgetHandler.DeleteAsync(id, cancellationToken);
            return Ok();
        }

    }
}
