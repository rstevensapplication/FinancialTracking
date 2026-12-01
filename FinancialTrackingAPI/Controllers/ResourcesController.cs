using FinancialTrackingAPI.Interfaces;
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
        private readonly IResourceHandler _resourceHandler;
        public ResourcesController(IResourceHandler resourceHandler)
        {
            _resourceHandler = resourceHandler;
        }


        [HttpPost("Checkin/{id}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType<ModelValidationResult>(StatusCodes.Status400BadRequest, Description = "Invalid values provided")]
        [ProducesResponseType(StatusCodes.Status404NotFound, Description = "Unable to find specified resource")]
        public async Task<IActionResult> CheckinAsync([Required, FromRoute] Guid id, [Required, FromQuery] decimal amount, CancellationToken cancellationToken)
        {
            if (!await _resourceHandler.ExistsAsync(id, cancellationToken))
                return NotFound();
            await _resourceHandler.CheckInAsync(id, amount, cancellationToken);
            return Ok();
        }

        [HttpGet("Checkin")]
        [ProducesResponseType<List<ResourceStateDto>>(StatusCodes.Status200OK, Description = "Returns all resources that need a checkin")]
        public async Task<IActionResult> GetCheckinReadyAsync(CancellationToken cancellationToken)
            => Ok(await _resourceHandler.GetCheckinReadyAsync(cancellationToken));

        [HttpGet]
        [ProducesResponseType<List<ResourceStateDto>>(StatusCodes.Status200OK)]
        public async Task<IActionResult> GetAllAsync(CancellationToken cancellationToken)
            => Ok(await _resourceHandler.GetAllAsync(cancellationToken));

        [HttpPost]
        [ProducesResponseType<Guid>(StatusCodes.Status200OK)]
        [ProducesResponseType<ModelValidationResult>(StatusCodes.Status400BadRequest, Description = "Payload fails model validation")]
        public async Task<IActionResult> AddAsync([FromBody, Required] ResourceDto resource, CancellationToken cancellationToken)
            => Ok(await _resourceHandler.AddAsync(resource, cancellationToken));

        [HttpPut]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType<ModelValidationResult>(StatusCodes.Status400BadRequest, Description = "Payload fails model validation")]
        [ProducesResponseType(StatusCodes.Status404NotFound, Description = "Unable to find specified resource")]
        public async Task<IActionResult> UpdateAsync([FromBody, Required] ResourceDto resource, CancellationToken cancellationToken)
        {
            if (!await _resourceHandler.ExistsAsync(resource.Id, cancellationToken))
                return NotFound();
            await _resourceHandler.UpdateAsync(resource, cancellationToken);
            return Ok();
        }

        [HttpDelete("{id}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound, Description = "Unable to find specified resource")]
        public async Task<IActionResult> DeleteAsync([FromRoute, Required] Guid id, CancellationToken cancellationToken)
        {
            if (!await _resourceHandler.ExistsAsync(id, cancellationToken))
                return NotFound();
            await _resourceHandler.DeleteAsync(id, cancellationToken);
            return Ok();
        }
    }
}
