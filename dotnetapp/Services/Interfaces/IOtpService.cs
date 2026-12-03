namespace dotnetapp.Services.Interfaces
{
    public interface IOtpService
    {
        string GenerateOtp();
        Task SendSameOtpToEmailAndPhoneAsync(string email, string phoneNumber, string otp, string purpose);
    }
}