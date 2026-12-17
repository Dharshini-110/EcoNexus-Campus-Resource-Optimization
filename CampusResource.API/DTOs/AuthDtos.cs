using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;

namespace CampusResource.API.DTOs
{
    // Administrator and Facility Manager registration
    public class RegisterRequestDto : IValidatableObject
    {
        [Required]
        [MaxLength(100)]
        public string FullName { get; set; } = string.Empty;

        [Required]
        [MaxLength(50)]
        public string EmployeeId { get; set; } = string.Empty;

        [Required]
        [MaxLength(100)]
        public string Department { get; set; } = string.Empty;

        [Required]
        [EmailAddress]
        [MaxLength(150)]
        public string Email { get; set; } = string.Empty;

        [Required]
        [MinLength(3)]
        [MaxLength(50)]
        public string Username { get; set; } = string.Empty;

        [Required]
        [MinLength(8)]
        public string Password { get; set; } = string.Empty;

        [Required]
        public string ConfirmPassword { get; set; } = string.Empty;

        public IEnumerable<ValidationResult> Validate(
            ValidationContext validationContext)
        {
            string normalizedFullName = Regex.Replace(
                (FullName ?? string.Empty).Trim(),
                @"\s+",
                " ");
            if (!Regex.IsMatch(
                    normalizedFullName,
                    @"^[\p{L}\p{M}]+(?:[ .'\u2019-][\p{L}\p{M}]+)*$"))
            {
                yield return new ValidationResult(
                    "Enter a valid name using letters and normal name separators.",
                    [nameof(FullName)]);
            }

            if (string.IsNullOrWhiteSpace(EmployeeId))
            {
                yield return new ValidationResult(
                    "Employee ID is required.",
                    [nameof(EmployeeId)]);
            }

            if (string.IsNullOrWhiteSpace(Department))
            {
                yield return new ValidationResult(
                    "Select a registered department.",
                    [nameof(Department)]);
            }

            if (!Regex.IsMatch(
                    (Email ?? string.Empty).Trim(),
                    @"^[^@\s]+@(?:[^@\s.]+\.)+[^@\s.]{2,}$"))
            {
                yield return new ValidationResult(
                    "Enter a complete email address, such as name@example.com.",
                    [nameof(Email)]);
            }

            if (string.IsNullOrWhiteSpace(Username) ||
                Username.Trim().Length < 3)
            {
                yield return new ValidationResult(
                    "Username must contain at least 3 non-space characters.",
                    [nameof(Username)]);
            }

            string password = Password ?? string.Empty;
            if (password.Length < 8 ||
                !password.Any(char.IsUpper) ||
                !password.Any(char.IsLower) ||
                !password.Any(char.IsDigit) ||
                !password.Any(character => !char.IsLetterOrDigit(character)))
            {
                yield return new ValidationResult(
                    "Password must be at least 8 characters and include uppercase, lowercase, a number, and a special character.",
                    [nameof(Password)]);
            }

            if (string.IsNullOrEmpty(ConfirmPassword))
            {
                yield return new ValidationResult(
                    "Confirm your password.",
                    [nameof(ConfirmPassword)]);
            }
            else if (!string.Equals(
                         password,
                         ConfirmPassword,
                         StringComparison.Ordinal))
            {
                yield return new ValidationResult(
                    "Passwords must match exactly.",
                    [nameof(ConfirmPassword)]);
            }
        }
    }

    // First administrator bootstrap
    public class BootstrapAdminDto : RegisterRequestDto
    {
        [Required]
        public string SetupKey { get; set; } = string.Empty;
    }

    // Login
    public class LoginRequestDto
    {
        [Required]
        public string Username { get; set; } = string.Empty;

        [Required]
        public string Password { get; set; } = string.Empty;
    }

    // Login response
    public class AuthResponseDto
    {
        public string Token { get; set; } = string.Empty;

        public int AppUserId { get; set; }

        public string Username { get; set; } = string.Empty;

        public string FullName { get; set; } = string.Empty;

        public string Role { get; set; } = string.Empty;

        public string Email { get; set; } = string.Empty;

        public bool IsPrimaryAdministrator { get; set; }
    }

    // Administrator approval or rejection
    public class ReviewRegistrationDto
    {
        [Required]
        public bool Approve { get; set; }

        public string? RejectionReason { get; set; }
    }

    public class AccountActivationDto
    {
        [Required]
        public bool IsActive { get; set; }
    }

    public class TransferAdministratorOwnershipDto
    {
        [Range(1, int.MaxValue)]
        public int NewOwnerId { get; set; }
    }

    // Forgot password
    public class ForgotPasswordDto
    {
        [Required]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;
    }

    // Reset password
    public class ResetPasswordDto
    {
        [Required]
        public string Token { get; set; } = string.Empty;

        [Required]
        [MinLength(8)]
        public string NewPassword { get; set; } = string.Empty;

        [Required]
        public string ConfirmPassword { get; set; } = string.Empty;
    }
}
