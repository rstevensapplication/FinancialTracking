using FinancialTrackingAPI.Interfaces;
using FinancialTrackingAPI.Models.DTOs;
using FinancialTrackingAPI.Options;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.Extensions.Options;

namespace FinancialTrackingAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class HistoryController : ControllerBase
    {
        private readonly IHistoryHandler _historyHandler;
        private readonly IExpenseHandler _expenseHandler;
        private readonly FinancialTrackingOptions _options;
        public HistoryController(IOptions<FinancialTrackingOptions> options, IHistoryHandler historyHandler, IExpenseHandler expenseHandler)
        {
            _options = options.Value;
            _historyHandler = historyHandler;
            _expenseHandler = expenseHandler;
        }

        [HttpGet]
        [ProducesResponseType<List<CategoryHistoryDto>>(StatusCodes.Status200OK)]
        [ProducesResponseType<ModelValidationResult>(StatusCodes.Status400BadRequest, Description = "Invalid range, or projection date falls outside the range")]
        public async Task<IActionResult> GetGraphAsync(
            [FromQuery] DateOnly? projectionDate,
            [FromQuery] DateOnly? start,
            [FromQuery] DateOnly? end,
            CancellationToken cancellationToken)
        {
            if (start != null && end != null && start > end)
                return BadRequest(new ModelValidationResult(nameof(start), "Start date must be before end date"));
            if (projectionDate != null && start != null && projectionDate < start)
                return BadRequest(new ModelValidationResult(nameof(projectionDate), "Projection date must be after start"));
            if (projectionDate != null && end != null && projectionDate > end)
                return BadRequest(new ModelValidationResult(nameof(projectionDate), "Projection date must be before end"));


            var actualEnd = end ?? DateOnly.FromDateTime(DateTime.Now);
            var actualStart = start ?? actualEnd.AddMonths(0 - _options.DefaultHistoryMonths);
            var actualProjectionDate = projectionDate ?? actualStart;

            var today = DateTime.Today;
            if (new DateOnly(actualProjectionDate.Year, actualProjectionDate.Month, 1) > new DateOnly(today.Year, today.Month, 1))
                return BadRequest(new ModelValidationResult(nameof(projectionDate), "Projection date must not be for a future month"));

            if (actualProjectionDate < actualStart) actualStart = actualProjectionDate;
            if (actualProjectionDate > actualEnd) actualEnd = actualProjectionDate;

            await _expenseHandler.ApplyAutomaticExpensesAsync(cancellationToken);
            return Ok(await _historyHandler.GetAsync(actualProjectionDate, actualStart, actualEnd, cancellationToken));
        }
    }
}
