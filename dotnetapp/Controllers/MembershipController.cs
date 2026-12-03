using System.Security.Claims;
using dotnetapp.Models.DTOs;
using dotnetapp.Models.Entities;
using dotnetapp.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace dotnetapp.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class MembershipController : ControllerBase
    {
        private readonly IMembershipService _membershipService;

        public MembershipController(IMembershipService membershipService)
        {
            _membershipService = membershipService;
        }

        [HttpGet("plans")]
        [AllowAnonymous]
        public async Task<IActionResult> GetPlans([FromQuery] string? search = null, [FromQuery] bool includeInactive = false)
        {
            var canIncludeInactive = includeInactive && User.IsInRole(UserRoles.Admin);
            var plans = await _membershipService.GetPlansAsync(canIncludeInactive, search);
            return Ok(plans);
        }

        [HttpPost("plans")]
        [Authorize(Roles = UserRoles.Admin)]
        public async Task<IActionResult> CreatePlan([FromBody] CreateMembershipPlanRequest request)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);
            var (success, data, message) = await _membershipService.CreatePlanAsync(request);
            if (!success) return BadRequest(new { message });
            return Ok(data);
        }

        [HttpPut("plans/by-name/{name}")]
        [Authorize(Roles = UserRoles.Admin)]
        public async Task<IActionResult> UpdatePlanByName(string name, [FromBody] UpdateMembershipPlanRequest request)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);
            var (success, data, message) = await _membershipService.UpdatePlanByNameAsync(name, request);
            if (!success) return BadRequest(new { message });
            return Ok(data);
        }

        [HttpDelete("plans/by-name/{name}")]
        [Authorize(Roles = UserRoles.Admin)]
        public async Task<IActionResult> DeletePlanByName(string name)
        {
            var (success, message) = await _membershipService.DeletePlanByNameAsync(name);
            if (!success) return NotFound(new { message });
            return Ok(new { message });
        }

        [HttpPost("subscribe")]
        [Authorize(Roles = UserRoles.User)]
        public async Task<IActionResult> Subscribe([FromBody] SubscribeMembershipRequest request)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);
            var userId = GetCurrentUserId();
            if (userId == null) return Unauthorized();

            var (success, data, message) = await _membershipService.InitiateSubscriptionAsync(userId.Value, request);
            if (!success) return BadRequest(new { message });

            return Ok(new { message, data });
        }

        [HttpGet("my/active")]
        [Authorize(Roles = UserRoles.User)]
        public async Task<IActionResult> GetMyActiveMembership()
        {
            var userId = GetCurrentUserId();
            if (userId == null) return Unauthorized();

            var membership = await _membershipService.GetActiveUserMembershipAsync(userId.Value);
            if (membership == null)
                return Ok(new { hasActiveMembership = false, message = "No active monthly membership." });

            return Ok(membership);
        }

        [HttpGet("my/history")]
        [Authorize(Roles = UserRoles.User)]
        public async Task<IActionResult> GetMyMembershipHistory()
        {
            var userId = GetCurrentUserId();
            if (userId == null) return Unauthorized();

            var history = await _membershipService.GetUserMembershipHistoryAsync(userId.Value);
            return Ok(history);
        }

        [HttpGet("admin/all")]
        [Authorize(Roles = UserRoles.Admin)]
        public async Task<IActionResult> GetAllUserMemberships([FromQuery] string? planSearch = null, [FromQuery] bool? activeOnly = null)
        {
            var list = await _membershipService.GetAllUserMembershipsAsync(planSearch, activeOnly);
            return Ok(list);
        }

        private int? GetCurrentUserId()
        {
            var claim = User.FindFirst("UserId")?.Value ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            return int.TryParse(claim, out var id) ? id : null;
        }
    }
}