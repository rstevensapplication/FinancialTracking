using FinancialTrackingAPI.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace FinancialTrackingAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class UtilitiesController : ControllerBase
    {
        [HttpGet("CheckApiOnline")]
        [AllowAnonymous]
        [ProducesResponseType(StatusCodes.Status200OK)]
        public IActionResult CheckApiOnline() => Ok();

        [HttpGet("ExpectedSubcategories")]
        [ProducesResponseType<Dictionary<BudgetCategory, List<string>>>(StatusCodes.Status200OK)]
        public Task<IActionResult> GetExpectedSubcategories() => throw new NotImplementedException();
    }
}
