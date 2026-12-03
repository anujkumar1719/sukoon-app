using dotnetapp.Models.DTOs;

namespace dotnetapp.Services.Interfaces
{
    public interface IAuthService
    {
        Task<(bool Success, string Message)> RegisterUserAsync(RegisterRequest request);
        Task<(bool Success, AuthResponse? Response, string Message)> VerifyRegistrationOtpAsync(VerifyOtpRequest request);
        Task<(bool Success, AuthResponse? Response, string Message, bool IsForbidden)> LoginUserOnlyAsync(LoginRequest request);
        Task<(bool Success, AuthResponse? Response, string Message, bool IsForbidden)> LoginAdminOnlyAsync(LoginRequest request);
        Task<(bool Success, string Message)> RegisterAdminByAdminAsync(CreateAdminRequest request);
        Task<(bool Success, string Message)> ForgotPasswordAsync(ForgotPasswordRequest request);
        Task<(bool Success, string Message)> ResetPasswordWithOtpAsync(ResetPasswordWithOtpRequest request);
    }
}