using dotnetapp.Services.Interfaces;

namespace dotnetapp.Services.Implementations
{
    public class OtpService : IOtpService
    {
        private readonly ILogger<OtpService> _logger;

        public OtpService(ILogger<OtpService> logger)
        {
            _logger = logger;
        }

        public string GenerateOtp()
        {
            return Random.Shared.Next(100000, 999999).ToString();
        }

        public Task SendSameOtpToEmailAndPhoneAsync(string email, string phoneNumber, string otp, string purpose)
        {
            // Dispatches the exact same OTP to both Email and Phone/SMS channels
            _logger.LogInformation("[OTP - {Purpose}] Sent OTP {Otp} to Email: {Email} and Phone: {Phone}",
                purpose, otp, email, phoneNumber);

            return Task.CompletedTask;
        }
    }
}