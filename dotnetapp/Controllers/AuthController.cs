using dotnetapp.Models.DTOs;
using dotnetapp.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace dotnetapp.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly IAuthService _authService;

        public AuthController(IAuthService authService)
        {
            _authService = authService;
        }

        [HttpPost("register")]
        [AllowAnonymous]
        public async Task<IActionResult> Register([FromBody] RegisterRequest request)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            var (success, message) = await _authService.RegisterUserAsync(request);
            if (!success) return BadRequest(new { message });

            return Ok(new { message });
        }

        [HttpPost("verify-otp")]
        [AllowAnonymous]
        public async Task<IActionResult> VerifyOtp([FromBody] VerifyOtpRequest request)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            var (success, response, message) = await _authService.VerifyRegistrationOtpAsync(request);
            if (!success) return BadRequest(new { message });

            return Ok(response);
        }

        [HttpPost("login")]
        [AllowAnonymous]
        public async Task<IActionResult> UserLogin([FromBody] LoginRequest request)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            var (success, response, message, isForbidden) = await _authService.LoginUserOnlyAsync(request);
            if (isForbidden) return StatusCode(StatusCodes.Status403Forbidden, new { message });
            if (!success) return Unauthorized(new { message });

            return Ok(response);
        }

        [HttpPost("admin-login")]
        [AllowAnonymous]
        public async Task<IActionResult> AdminLogin([FromBody] LoginRequest request)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            var (success, response, message, isForbidden) = await _authService.LoginAdminOnlyAsync(request);
            if (isForbidden) return StatusCode(StatusCodes.Status403Forbidden, new { message });
            if (!success) return Unauthorized(new { message });

            return Ok(response);
        }

        [HttpPost("register-admin")]
        [Authorize(Roles = UserRoles.Admin)]
        public async Task<IActionResult> RegisterAdmin([FromBody] CreateAdminRequest request)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            var (success, message) = await _authService.RegisterAdminByAdminAsync(request);
            if (!success) return BadRequest(new { message });

            return Ok(new { message });
        }

        [HttpPost("forgot-password")]
        [AllowAnonymous]
        public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordRequest request)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            var (success, message) = await _authService.ForgotPasswordAsync(request);
            if (!success) return BadRequest(new { message });

            return Ok(new { message });
        }

        [HttpPost("reset-password")]
        [AllowAnonymous]
        public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordWithOtpRequest request)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            var (success, message) = await _authService.ResetPasswordWithOtpAsync(request);
            if (!success) return BadRequest(new { message });

            return Ok(new { message });
        }
    }
}