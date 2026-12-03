using System.ComponentModel.DataAnnotations;
using dotnetapp.Validation;

namespace dotnetapp.Models.DTOs
{
    public class RegisterRequest
    {
        [Required, EmailAddress, MaxLength(150)]
        public string Email { get; set; } = string.Empty;

        [Required, RegularExpression(@"^[0-9]{10,15}$", ErrorMessage = "Phone number must be 10 to 15 digits.")]
        public string PhoneNumber { get; set; } = string.Empty;

        [Required, StrongPassword]
        public string Password { get; set; } = string.Empty;
    }

    public class VerifyOtpRequest
    {
        [Required, MaxLength(150)]
        public string EmailOrPhone { get; set; } = string.Empty;

        [Required, RegularExpression(@"^[0-9]{6}$", ErrorMessage = "OTP must be a 6-digit number.")]
        public string Otp { get; set; } = string.Empty;
    }

    public class LoginRequest
    {
        [Required, MaxLength(150)]
        public string EmailOrPhone { get; set; } = string.Empty;

        [Required]
        public string Password { get; set; } = string.Empty;
    }

    public class CreateAdminRequest
    {
        [Required, EmailAddress, MaxLength(150)]
        public string Email { get; set; } = string.Empty;

        [Required, RegularExpression(@"^[0-9]{10,15}$", ErrorMessage = "Phone number must be 10 to 15 digits.")]
        public string PhoneNumber { get; set; } = string.Empty;

        [Required, StrongPassword]
        public string Password { get; set; } = string.Empty;
    }

    public class ForgotPasswordRequest
    {
        [Required, MaxLength(150)]
        public string EmailOrPhone { get; set; } = string.Empty;
    }

    public class ResetPasswordWithOtpRequest
    {
        [Required, MaxLength(150)]
        public string EmailOrPhone { get; set; } = string.Empty;

        [Required, RegularExpression(@"^[0-9]{6}$", ErrorMessage = "OTP must be a 6-digit number.")]
        public string Otp { get; set; } = string.Empty;

        [Required, StrongPassword]
        public string NewPassword { get; set; } = string.Empty;
    }

    public class AuthResponse
    {
        public string Token { get; set; } = string.Empty;
        public int UserId { get; set; }
        public string Role { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string PhoneNumber { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
    }
}