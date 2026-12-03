using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using System.Text.RegularExpressions;
using dotnetapp.Data;
using dotnetapp.Models.DTOs;
using dotnetapp.Models.Entities;
using dotnetapp.Services.Interfaces;
using dotnetapp.Validation;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

namespace dotnetapp.Services.Implementations
{
    public class AuthService : IAuthService
    {
        private static readonly Regex DigitsOnlyRegex = new(@"^[0-9]{10,15}$", RegexOptions.Compiled);
        private static readonly Regex OtpRegex = new(@"^[0-9]{6}$", RegexOptions.Compiled);

        private readonly ApplicationDbContext _context;
        private readonly IOtpService _otpService;
        private readonly IConfiguration _config;

        public AuthService(ApplicationDbContext context, IOtpService otpService, IConfiguration config)
        {
            _context = context;
            _otpService = otpService;
            _config = config;
        }

        public async Task<(bool Success, string Message)> RegisterUserAsync(RegisterRequest request)
        {
            var (passwordValid, passwordError) = PasswordPolicy.Validate(request.Password);
            if (!passwordValid)
                return (false, passwordError);

            var email = NormalizeEmail(request.Email);
            var phone = NormalizePhone(request.PhoneNumber);

            if (string.IsNullOrWhiteSpace(email) || !email.Contains('@'))
                return (false, "A valid email address is required.");

            if (!DigitsOnlyRegex.IsMatch(phone))
                return (false, "Phone number must contain 10 to 15 digits.");

            var phoneAlreadyUsed = await _context.Users.AnyAsync(u => u.PhoneNumber == phone);
            if (phoneAlreadyUsed)
                return (false, "This mobile number has already been used and cannot be registered again.");

            var emailAlreadyUsed = await _context.Users.AnyAsync(u => u.Email == email);
            if (emailAlreadyUsed)
                return (false, "This email address has already been used and cannot be registered again.");

            var otp = _otpService.GenerateOtp();
            var user = new User
            {
                Email = email,
                PhoneNumber = phone,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
                Role = UserRoles.User,
                IsVerified = false,
                PendingOtp = otp,
                OtpExpiresAtUtc = DateTime.UtcNow.AddMinutes(10),
                CreatedAtUtc = DateTime.UtcNow
            };

            _context.Users.Add(user);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                return (false, "This email address or mobile number has already been used.");
            }

            await _otpService.SendSameOtpToEmailAndPhoneAsync(email, phone, otp, "Registration Verification");
            return (true, "Registration initiated. The same OTP has been sent to your email and phone number.");
        }

        public async Task<(bool Success, AuthResponse? Response, string Message)> VerifyRegistrationOtpAsync(VerifyOtpRequest request)
        {
            var identifier = NormalizeIdentifier(request.EmailOrPhone);
            var otp = request.Otp.Trim();

            if (string.IsNullOrEmpty(identifier))
                return (false, null, "Email or phone number is required.");

            if (!OtpRegex.IsMatch(otp))
                return (false, null, "OTP must be a valid 6-digit number.");

            var user = await _context.Users
                .FirstOrDefaultAsync(u => u.Email == identifier || u.PhoneNumber == identifier);

            if (user == null)
                return (false, null, "Account not found.");

            if (user.IsVerified)
                return (false, null, "Account is already verified. Please log in.");

            if (string.IsNullOrEmpty(user.PendingOtp) || user.PendingOtp != otp)
                return (false, null, "Invalid OTP.");

            if (user.OtpExpiresAtUtc == null || user.OtpExpiresAtUtc < DateTime.UtcNow)
                return (false, null, "OTP has expired. Please request a new OTP.");

            user.IsVerified = true;
            user.PendingOtp = null;
            user.OtpExpiresAtUtc = null;
            await _context.SaveChangesAsync();

            var token = GenerateJwtToken(user);
            return (true, BuildAuthResponse(user, token, "Account verified successfully."), "Account verified successfully.");
        }

        public async Task<(bool Success, AuthResponse? Response, string Message, bool IsForbidden)> LoginUserOnlyAsync(LoginRequest request)
        {
            var identifier = NormalizeIdentifier(request.EmailOrPhone);
            if (string.IsNullOrEmpty(identifier) || string.IsNullOrEmpty(request.Password))
                return (false, null, "Email/phone and password are required.", false);

            var user = await _context.Users
                .FirstOrDefaultAsync(u => u.Email == identifier || u.PhoneNumber == identifier);

            if (user == null || !BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
                return (false, null, "Invalid email/phone or password.", false);

            if (user.Role != UserRoles.User)
                return (false, null, "Admin accounts cannot log in through the User portal. Use the dedicated Admin login portal.", true);

            if (!user.IsVerified)
                return (false, null, "Please verify your account using the OTP sent to your email and phone.", false);

            var token = GenerateJwtToken(user);
            return (true, BuildAuthResponse(user, token, "User login successful."), "User login successful.", false);
        }

        public async Task<(bool Success, AuthResponse? Response, string Message, bool IsForbidden)> LoginAdminOnlyAsync(LoginRequest request)
        {
            var identifier = NormalizeIdentifier(request.EmailOrPhone);
            if (string.IsNullOrEmpty(identifier) || string.IsNullOrEmpty(request.Password))
                return (false, null, "Admin email/phone and password are required.", false);

            var user = await _context.Users
                .FirstOrDefaultAsync(u => u.Email == identifier || u.PhoneNumber == identifier);

            if (user == null || !BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
                return (false, null, "Invalid admin credentials.", false);

            if (user.Role != UserRoles.Admin)
                return (false, null, "Access denied. Only Admin profiles can log into the Admin portal.", true);

            if (!user.IsVerified)
                return (false, null, "Admin account is not verified.", false);

            var token = GenerateJwtToken(user);
            return (true, BuildAuthResponse(user, token, "Admin login successful."), "Admin login successful.", false);
        }

        public async Task<(bool Success, string Message)> RegisterAdminByAdminAsync(CreateAdminRequest request)
        {
            var (passwordValid, passwordError) = PasswordPolicy.Validate(request.Password);
            if (!passwordValid)
                return (false, passwordError);

            var email = NormalizeEmail(request.Email);
            var phone = NormalizePhone(request.PhoneNumber);

            if (string.IsNullOrWhiteSpace(email) || !email.Contains('@'))
                return (false, "A valid email address is required.");

            if (!DigitsOnlyRegex.IsMatch(phone))
                return (false, "Phone number must contain 10 to 15 digits.");

            var phoneAlreadyUsed = await _context.Users.AnyAsync(u => u.PhoneNumber == phone);
            if (phoneAlreadyUsed)
                return (false, "This mobile number has already been used and cannot be assigned to another account.");

            var emailAlreadyUsed = await _context.Users.AnyAsync(u => u.Email == email);
            if (emailAlreadyUsed)
                return (false, "This email address has already been used and cannot be assigned to another account.");

            var newAdmin = new User
            {
                Email = email,
                PhoneNumber = phone,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
                Role = UserRoles.Admin,
                IsVerified = true,
                CreatedAtUtc = DateTime.UtcNow
            };

            _context.Users.Add(newAdmin);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                return (false, "This email address or mobile number has already been used.");
            }

            return (true, "New Admin profile registered successfully.");
        }

        public async Task<(bool Success, string Message)> ForgotPasswordAsync(ForgotPasswordRequest request)
        {
            var identifier = NormalizeIdentifier(request.EmailOrPhone);
            if (string.IsNullOrEmpty(identifier))
                return (false, "Email or phone number is required.");

            var user = await _context.Users
                .FirstOrDefaultAsync(u => u.Email == identifier || u.PhoneNumber == identifier);

            if (user == null)
                return (false, "No account found with that email or phone number.");

            var otp = _otpService.GenerateOtp();
            user.PendingOtp = otp;
            user.OtpExpiresAtUtc = DateTime.UtcNow.AddMinutes(10);
            await _context.SaveChangesAsync();

            await _otpService.SendSameOtpToEmailAndPhoneAsync(user.Email, user.PhoneNumber, otp, "Password Reset");
            return (true, "Password reset OTP has been sent to both your registered email and phone number.");
        }

        public async Task<(bool Success, string Message)> ResetPasswordWithOtpAsync(ResetPasswordWithOtpRequest request)
        {
            var identifier = NormalizeIdentifier(request.EmailOrPhone);
            var otp = request.Otp.Trim();

            if (string.IsNullOrEmpty(identifier))
                return (false, "Email or phone number is required.");

            if (!OtpRegex.IsMatch(otp))
                return (false, "OTP must be a valid 6-digit number.");

            var user = await _context.Users
                .FirstOrDefaultAsync(u => u.Email == identifier || u.PhoneNumber == identifier);

            if (user == null)
                return (false, "Account not found.");

            if (string.IsNullOrEmpty(user.PendingOtp) || user.PendingOtp != otp)
                return (false, "Invalid OTP.");

            if (user.OtpExpiresAtUtc == null || user.OtpExpiresAtUtc < DateTime.UtcNow)
                return (false, "OTP has expired. Please request a new password reset OTP.");

            var (passwordValid, passwordError) = PasswordPolicy.Validate(request.NewPassword);
            if (!passwordValid)
                return (false, passwordError);

            if (BCrypt.Net.BCrypt.Verify(request.NewPassword, user.PasswordHash))
                return (false, "New password cannot be the same as your current password.");

            user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.NewPassword);
            user.PendingOtp = null;
            user.OtpExpiresAtUtc = null;
            user.IsVerified = true;
            await _context.SaveChangesAsync();

            return (true, "Password reset successful. You can now log in with your new password.");
        }

        private static string NormalizeEmail(string? email) =>
            (email ?? string.Empty).Trim().ToLowerInvariant();

        private static string NormalizePhone(string? phone) =>
            (phone ?? string.Empty).Trim();

        private static string NormalizeIdentifier(string? identifier) =>
            (identifier ?? string.Empty).Trim().ToLowerInvariant();

        private string GenerateJwtToken(User user)
        {
            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_config["Jwt:Key"]!));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var claims = new List<Claim>
            {
                new Claim("UserId", user.UserId.ToString()),
                new Claim(ClaimTypes.NameIdentifier, user.UserId.ToString()),
                new Claim(ClaimTypes.Email, user.Email),
                new Claim("PhoneNumber", user.PhoneNumber),
                new Claim(ClaimTypes.Role, user.Role)
            };

            var expiryMinutes = int.TryParse(_config["Jwt:ExpiryMinutes"], out var mins) ? mins : 1440;

            var token = new JwtSecurityToken(
                issuer: _config["Jwt:Issuer"],
                audience: _config["Jwt:Audience"],
                claims: claims,
                expires: DateTime.UtcNow.AddMinutes(expiryMinutes),
                signingCredentials: creds
            );

            return new JwtSecurityTokenHandler().WriteToken(token);
        }

        private static AuthResponse BuildAuthResponse(User user, string token, string message) => new()
        {
            Token = token,
            UserId = user.UserId,
            Role = user.Role,
            Email = user.Email,
            PhoneNumber = user.PhoneNumber,
            Message = message
        };
    }
}