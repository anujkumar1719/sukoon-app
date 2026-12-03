using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;

namespace dotnetapp.Validation
{
    public static class PasswordPolicy
    {
        public const int MinLength = 8;
        public const int MaxLength = 100;

        private static readonly Regex UppercaseRegex = new(@"[A-Z]", RegexOptions.Compiled);
        private static readonly Regex LowercaseRegex = new(@"[a-z]", RegexOptions.Compiled);
        private static readonly Regex DigitRegex = new(@"[0-9]", RegexOptions.Compiled);
        private static readonly Regex SpecialCharRegex = new(@"[^a-zA-Z0-9\s]", RegexOptions.Compiled);

        public static (bool IsValid, string ErrorMessage) Validate(string? password)
        {
            if (string.IsNullOrEmpty(password))
                return (false, "Password is required.");

            if (password.Length < MinLength || password.Length > MaxLength)
                return (false, $"Password must be between {MinLength} and {MaxLength} characters.");

            if (password.Any(char.IsWhiteSpace))
                return (false, "Password cannot contain spaces or whitespace.");

            if (!UppercaseRegex.IsMatch(password))
                return (false, "Password must contain at least one uppercase letter (A-Z).");

            if (!LowercaseRegex.IsMatch(password))
                return (false, "Password must contain at least one lowercase letter (a-z).");

            if (!DigitRegex.IsMatch(password))
                return (false, "Password must contain at least one number (0-9).");

            if (!SpecialCharRegex.IsMatch(password))
                return (false, "Password must contain at least one special character.");

            return (true, string.Empty);
        }
    }

    [AttributeUsage(AttributeTargets.Property | AttributeTargets.Field, AllowMultiple = false)]
    public sealed class StrongPasswordAttribute : ValidationAttribute
    {
        protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
        {
            var (isValid, errorMessage) = PasswordPolicy.Validate(value as string);
            return isValid ? ValidationResult.Success : new ValidationResult(errorMessage);
        }
    }
}