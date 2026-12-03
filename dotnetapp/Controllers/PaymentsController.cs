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
    [Authorize]
    public class PaymentsController : ControllerBase
    {
        private readonly IPaymentService _paymentService;

        public PaymentsController(IPaymentService paymentService)
        {
            _paymentService = paymentService;
        }

        [HttpPost("{paymentId:int}/verify")]
        [Authorize(Roles = UserRoles.User)]
        public async Task<IActionResult> VerifyPayment(int paymentId, [FromBody] VerifyPaymentRequest request)
        {
            var userId = GetCurrentUserId();
            if (userId == null) return Unauthorized();

            var (success, data, message) = await _paymentService.VerifyPaymentAsync(userId.Value, paymentId, request);
            if (!success) return BadRequest(new { message });

            return Ok(new { message, data });
        }

        [HttpGet("my")]
        [Authorize(Roles = UserRoles.User)]
        public async Task<IActionResult> GetMyPayments()
        {
            var userId = GetCurrentUserId();
            if (userId == null) return Unauthorized();

            var payments = await _paymentService.GetUserPaymentsAsync(userId.Value);
            return Ok(payments);
        }

        [HttpGet("admin/all")]
        [Authorize(Roles = UserRoles.Admin)]
        public async Task<IActionResult> GetAllPayments([FromQuery] string? status = null, [FromQuery] string? purpose = null)
        {
            var payments = await _paymentService.GetAllPaymentsAsync(status, purpose);
            return Ok(payments);
        }

        private int? GetCurrentUserId()
        {
            var claim = User.FindFirst("UserId")?.Value ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            return int.TryParse(claim, out var id) ? id : null;
        }
    }
}