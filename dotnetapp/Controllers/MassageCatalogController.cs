using dotnetapp.Models.DTOs;
using dotnetapp.Models.Entities;
using dotnetapp.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace dotnetapp.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class MassageCatalogController : ControllerBase
    {
        private readonly IMassageCatalogService _catalogService;

        public MassageCatalogController(IMassageCatalogService catalogService)
        {
            _catalogService = catalogService;
        }

        [HttpGet("types")]
        [AllowAnonymous]
        public async Task<IActionResult> GetTypes([FromQuery] string? search = null, [FromQuery] bool includeInactive = false)
        {
            var canIncludeInactive = includeInactive && User.IsInRole(UserRoles.Admin);
            var types = await _catalogService.GetAllMassageTypesAsync(canIncludeInactive, search);
            return Ok(types);
        }

        [HttpGet("types/by-name/{name}")]
        [AllowAnonymous]
        public async Task<IActionResult> GetTypeByName(string name, [FromQuery] bool includeInactive = false)
        {
            var canIncludeInactive = includeInactive && User.IsInRole(UserRoles.Admin);
            var type = await _catalogService.GetMassageTypeByNameAsync(name, canIncludeInactive);
            if (type == null) return NotFound(new { message = $"Massage type '{name}' not found." });
            return Ok(type);
        }

        [HttpPost("types")]
        [Authorize(Roles = UserRoles.Admin)]
        public async Task<IActionResult> CreateType([FromBody] CreateMassageTypeRequest request)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            var (success, data, message) = await _catalogService.CreateMassageTypeAsync(request);
            if (!success) return BadRequest(new { message });

            return CreatedAtAction(nameof(GetTypeByName), new { name = data!.Name }, data);
        }

        [HttpPut("types/by-name/{name}")]
        [Authorize(Roles = UserRoles.Admin)]
        public async Task<IActionResult> UpdateTypeByName(string name, [FromBody] UpdateMassageTypeRequest request)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            var (success, data, message) = await _catalogService.UpdateMassageTypeByNameAsync(name, request);
            if (!success) return BadRequest(new { message });

            return Ok(data);
        }

        [HttpDelete("types/by-name/{name}")]
        [Authorize(Roles = UserRoles.Admin)]
        public async Task<IActionResult> DeleteTypeByName(string name)
        {
            var (success, message) = await _catalogService.DeleteMassageTypeByNameAsync(name);
            if (!success) return NotFound(new { message });

            return Ok(new { message });
        }

        [HttpPost("rates")]
        [Authorize(Roles = UserRoles.Admin)]
        public async Task<IActionResult> AddRate([FromBody] CreateMassageRateRequest request)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            var (success, data, message) = await _catalogService.AddRateAsync(request);
            if (!success) return BadRequest(new { message });

            return Ok(data);
        }

        [HttpPut("rates/by-name/{massageName}/{currentDurationMinutes:int}")]
        [Authorize(Roles = UserRoles.Admin)]
        public async Task<IActionResult> UpdateRateByMassageName(
            string massageName,
            int currentDurationMinutes,
            [FromBody] UpdateMassageRateRequest request)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            var (success, data, message) = await _catalogService.UpdateRateByMassageNameAsync(
                massageName,
                currentDurationMinutes,
                request);

            if (!success) return BadRequest(new { message });

            return Ok(data);
        }

        [HttpDelete("rates/by-name/{massageName}/{durationMinutes:int}")]
        [Authorize(Roles = UserRoles.Admin)]
        public async Task<IActionResult> DeleteRateByMassageName(string massageName, int durationMinutes)
        {
            var (success, message) = await _catalogService.DeleteRateByMassageNameAsync(massageName, durationMinutes);
            if (!success) return NotFound(new { message });

            return Ok(new { message });
        }
    }
}