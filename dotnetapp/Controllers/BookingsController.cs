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
    public class BookingsController : ControllerBase
    {
        private readonly IBookingService _bookingService;

        public BookingsController(IBookingService bookingService)
        {
            _bookingService = bookingService;
        }

        [HttpGet("available-slots")]
        [AllowAnonymous]
        public async Task<IActionResult> GetAvailableSlots(
            [FromQuery] string massageName,
            [FromQuery] DateOnly date,
            [FromQuery] int? durationMinutes = null)
        {
            var (success, data, message) = await _bookingService.GetAvailableSlotsAsync(massageName, date, durationMinutes);
            if (!success) return BadRequest(new { message });
            return Ok(new { message, data });
        }

        [HttpPost("quote")]
        [Authorize(Roles = UserRoles.User)]
        public async Task<IActionResult> GetPriceQuote([FromBody] PriceQuoteRequest request)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);
            var userId = GetCurrentUserId();
            if (userId == null) return Unauthorized();

            var (success, data, message) = await _bookingService.CalculatePriceQuoteAsync(userId.Value, request);
            if (!success) return BadRequest(new { message });
            return Ok(data);
        }

        [HttpPost]
        [Authorize(Roles = UserRoles.User)]
        public async Task<IActionResult> CreateBooking([FromBody] CreateBookingRequest request)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);
            var userId = GetCurrentUserId();
            if (userId == null) return Unauthorized();

            var (success, data, message) = await _bookingService.CreateBookingAsync(userId.Value, request);
            if (!success) return BadRequest(new { message });
            return Ok(new { message, data });
        }

        [HttpGet("my")]
        [Authorize(Roles = UserRoles.User)]
        public async Task<IActionResult> GetMyBookings()
        {
            var userId = GetCurrentUserId();
            if (userId == null) return Unauthorized();

            var bookings = await _bookingService.GetUserBookingsAsync(userId.Value);
            return Ok(bookings);
        }

        [HttpPut("{bookingId:int}/cancel")]
        [Authorize(Roles = UserRoles.User)]
        public async Task<IActionResult> CancelMyBooking(int bookingId)
        {
            var userId = GetCurrentUserId();
            if (userId == null) return Unauthorized();

            var (success, message) = await _bookingService.CancelBookingByUserAsync(userId.Value, bookingId);
            if (!success) return BadRequest(new { message });
            return Ok(new { message });
        }

        [HttpGet]
        [Authorize(Roles = UserRoles.Admin)]
        public async Task<IActionResult> GetAllBookings([FromQuery] string? status = null, [FromQuery] string? massageSearch = null)
        {
            var bookings = await _bookingService.GetAllBookingsAsync(status, massageSearch);
            return Ok(bookings);
        }

        [HttpPatch("{bookingId:int}/status")]
        [Authorize(Roles = UserRoles.Admin)]
        public async Task<IActionResult> UpdateBookingStatus(int bookingId, [FromBody] UpdateBookingStatusRequest request)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            var (success, data, message) = await _bookingService.UpdateStatusByAdminAsync(bookingId, request.Status);
            if (!success) return BadRequest(new { message });
            return Ok(data);
        }

        private int? GetCurrentUserId()
        {
            var claim = User.FindFirst("UserId")?.Value ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            return int.TryParse(claim, out var id) ? id : null;
        }
    }
}