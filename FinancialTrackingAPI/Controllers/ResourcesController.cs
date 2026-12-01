using FinancialTrackingAPI.Models.DTOs;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using System.ComponentModel.DataAnnotations;

namespace FinancialTrackingAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ResourcesController : ControllerBase
    {
        [HttpPost("Checkin/{resourceId}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType<ModelValidationResult>(StatusCodes.Status400BadRequest, Description = "Invalid values provided")]
        [ProducesResponseType(StatusCodes.Status404NotFound, Description = "Unable to find specified resource")]
        public Task<IActionResult> CheckinAsync([Required, FromRoute] Guid resourceId, [Required, FromQuery] decimal amount) => throw new NotImplementedException();

        [HttpGet("Checkin")]
        [ProducesResponseType<List<ResourceState>>(StatusCodes.Status200OK, Description = "Returns all resources that need a checkin")]
        public Task<IActionResult> GetCheckinReadyAsync() => throw new NotImplementedException();

        [HttpGet]
        [ProducesResponseType<List<ResourceState>>(StatusCodes.Status200OK)]
        public Task<IActionResult> GetAllAsync() => throw new NotImplementedException();

        [HttpPost]
        [ProducesResponseType<Guid>(StatusCodes.Status200OK)]
        [ProducesResponseType<ModelValidationResult>(StatusCodes.Status400BadRequest, Description = "Payload fails model validation")]
        public Task<IActionResult> AddAsync([FromBody, Required] Resource resource) => throw new NotImplementedException();

        [HttpPut]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType<ModelValidationResult>(StatusCodes.Status400BadRequest, Description = "Payload fails model validation")]
        [ProducesResponseType(StatusCodes.Status404NotFound, Description = "Unable to find specified resource")]
        public Task<IActionResult> UpdateAsync([FromBody, Required] Resource resource) => throw new NotImplementedException();

        [HttpDelete("{id}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound, Description = "Unable to find specified resource")]
        public Task<IActionResult> DeleteAsync([FromRoute, Required] Guid id) => throw new NotImplementedException();
    }
}
