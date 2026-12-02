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
        public async Task<IActionResult> CheckinAsync([Required, FromRoute] Guid id, [Required, FromQuery, MaxPrecision(2), Range(typeof(decimal), "-92233720368547758", "92233720368547758")] decimal amount, CancellationToken cancellationToken)
        {
            try { await _resourceHandler.CheckInAsync(id, amount, cancellationToken); }
            catch (KeyNotFoundException) { return NotFound(); }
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
            try { await _resourceHandler.UpdateAsync(resource, cancellationToken); }
            catch (KeyNotFoundException) { return NotFound(); }
            return Ok();
        }

        [HttpDelete("{id}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound, Description = "Unable to find specified resource")]
        public async Task<IActionResult> DeleteAsync([FromRoute, Required] Guid id, CancellationToken cancellationToken)
        {
            try { await _resourceHandler.DeleteAsync(id, cancellationToken); }
            catch (KeyNotFoundException) { return NotFound(); }
            return Ok();
        }
    }
}
