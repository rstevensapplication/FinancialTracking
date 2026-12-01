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
        [HttpGet("Income")]
        [ProducesResponseType<List<ProjectedIncome>>(StatusCodes.Status200OK)]
        public Task<IActionResult> GetIncomeAsync() => throw new NotImplementedException();

        [HttpPost("Income")]
        [ProducesResponseType<Guid>(StatusCodes.Status200OK)]
        [ProducesResponseType<ModelValidationResult>(StatusCodes.Status400BadRequest, Description = "Provided payload fails model validation rules")]
        public Task<IActionResult> AddIncomeAsync([Required, FromBody] ProjectedIncome income) => throw new NotImplementedException();

        [HttpPut("Income")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType<ModelValidationResult>(StatusCodes.Status400BadRequest, Description = "Provided payload fails model validation rules")]
        [ProducesResponseType(StatusCodes.Status404NotFound, Description = "Unable to find specified item")]
        public Task<IActionResult> EditIncomeAsync([Required, FromBody] ProjectedIncome income) => throw new NotImplementedException();

        [HttpDelete("Income/{id}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound, Description = "Unable to find specified item")]
        public Task<IActionResult> DeleteIncomeAsync([FromRoute, Required] Guid id) => throw new NotImplementedException();

        [HttpGet("Expenditure")]
        [ProducesResponseType<List<ProjectedExpenditure>>(StatusCodes.Status200OK)]
        public Task<IActionResult> GetExpendituresAsync() => throw new NotImplementedException();

        [HttpPost("Expenditure")]
        [ProducesResponseType<Guid>(StatusCodes.Status200OK)]
        [ProducesResponseType<ModelValidationResult>(StatusCodes.Status400BadRequest, Description = "Provided payload fails model validation rules")]
        public Task<IActionResult> AddExpenditureAsync([FromBody, Required] ProjectedExpenditure expenditure) => throw new NotImplementedException();

        [HttpPut("Expenditure")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType<ModelValidationResult>(StatusCodes.Status400BadRequest, Description = "Provided payload fails model validation rules")]
        [ProducesResponseType(StatusCodes.Status404NotFound, Description = "Unable to find specified item")]
        public Task<IActionResult> EditExpenditureAsync([FromBody, Required] ProjectedExpenditure expenditure) => throw new NotImplementedException();

        [HttpDelete("Expenditure/{id}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound, Description = "Unable to find specified item")]
        public Task<IActionResult> DeleteExpenditureAsync([FromRoute, Required] Guid id) => throw new NotImplementedException();

    }
}
