using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using CampusResource.API.Data;
using CampusResource.API.DTOs;
using CampusResource.API.Models;
using CampusResource.API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

namespace CampusResource.API.Controllers
{
    [ApiController]
    [Authorize]
    [Route("api/auth")]
    public class AuthController : ControllerBase
    {
        private readonly CampusDbContext _context;
        private readonly IPasswordHasher<AppUser> _passwordHasher;
        private readonly IEmailSender _emailSender;
        private readonly IConfiguration _configuration;
        private readonly ILogger<AuthController> _logger;

        public AuthController(
            CampusDbContext context,
            IPasswordHasher<AppUser> passwordHasher,
            IEmailSender emailSender,
            IConfiguration configuration,
            ILogger<AuthController> logger)
        {
            _context = context;
            _passwordHasher = passwordHasher;
            _emailSender = emailSender;
            _configuration = configuration;
            _logger = logger;
        }

        // FIRST ADMINISTRATOR BOOTSTRAP

        [AllowAnonymous]
        [HttpPost("bootstrap-administrator")]
        public async Task<IActionResult> BootstrapAdministrator(
            BootstrapAdminDto dto)
        {
            var setupKey =
                _configuration["Auth:BootstrapSetupKey"];

            if (string.IsNullOrWhiteSpace(setupKey))
                return StatusCode(503, "Bootstrap is not configured.");

            var suppliedKey = Encoding.UTF8.GetBytes(dto.SetupKey);
            var configuredKey = Encoding.UTF8.GetBytes(setupKey);

            if (suppliedKey.Length != configuredKey.Length ||
                !CryptographicOperations.FixedTimeEquals(
                    suppliedKey, configuredKey))
            {
                return Unauthorized("Invalid setup key.");
            }

            await using var transaction =
                await _context.Database.BeginTransactionAsync(
                    System.Data.IsolationLevel.Serializable);

            if (await _context.AppUsers.AnyAsync(u =>
                u.Role == "Administrator" && u.IsPrimaryAdministrator))
            {
                await transaction.RollbackAsync();
                return Conflict(
                    "A primary Administrator already exists."
                );
            }

            if (dto.Password != dto.ConfirmPassword)
                return BadRequest("Passwords do not match.");

            if (await UserDetailsExist(dto))
                return Conflict("Email, username or employee ID already exists.");

            var admin = new AppUser
            {
                FullName = dto.FullName.Trim(),
                EmployeeId = dto.EmployeeId.Trim(),
                Department = dto.Department.Trim(),
                Email = dto.Email.Trim().ToLowerInvariant(),
                Username = dto.Username.Trim(),
                Role = "Administrator",
                IsActive = true,
                IsPrimaryAdministrator = true
            };

            admin.PasswordHash =
                _passwordHasher.HashPassword(admin, dto.Password);

            _context.AppUsers.Add(admin);

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return Ok(new
            {
                message = "First Administrator created successfully."
            });
        }

        // ADMINISTRATOR REGISTRATION

        [AllowAnonymous]
        [HttpPost("register/administrator")]
        public Task<IActionResult> RegisterAdministrator(
            RegisterRequestDto dto)
        {
            return RegisterUser(dto, "Administrator");
        }

        // FACILITY MANAGER REGISTRATION

        [AllowAnonymous]
        [HttpPost("register/facility-manager")]
        public Task<IActionResult> RegisterFacilityManager(
            RegisterRequestDto dto)
        {
            return RegisterUser(dto, "Facility Manager");
        }

        // COMMON REGISTRATION METHOD

        private async Task<IActionResult> RegisterUser(
            RegisterRequestDto dto,
            string role)
        {
            string email = dto.Email.Trim().ToLowerInvariant();
            string username = dto.Username.Trim();
            string employeeId = dto.EmployeeId.Trim();
            string department = dto.Department.Trim();
            dto.FullName = string.Join(
                ' ',
                dto.FullName.Split(
                    (char[]?)null,
                    StringSplitOptions.RemoveEmptyEntries));

            await using var transaction =
                await _context.Database.BeginTransactionAsync(
                    System.Data.IsolationLevel.Serializable);

            var errors = new Dictionary<string, string[]>(
                StringComparer.OrdinalIgnoreCase);

            bool departmentExists = await _context.Departments.AnyAsync(item =>
                item.DepartmentName.ToLower() == department.ToLower());
            if (!departmentExists)
                errors[nameof(dto.Department)] =
                    ["Select a valid registered department."];

            bool emailExists = await _context.AppUsers.AnyAsync(user =>
                user.Email.ToLower() == email) ||
                await _context.RegistrationRequests.AnyAsync(request =>
                    request.Status == "Pending" &&
                    request.Email.ToLower() == email);
            if (emailExists)
                errors[nameof(dto.Email)] =
                    ["This email address is already registered or has a pending request."];

            bool usernameExists = await _context.AppUsers.AnyAsync(user =>
                user.Username.ToLower() == username.ToLowerInvariant()) ||
                await _context.RegistrationRequests.AnyAsync(request =>
                    request.Status == "Pending" &&
                    request.Username.ToLower() == username.ToLowerInvariant());
            if (usernameExists)
                errors[nameof(dto.Username)] =
                    ["This username is already registered or has a pending request."];

            bool employeeIdExists = await _context.AppUsers.AnyAsync(user =>
                user.EmployeeId.ToLower() == employeeId.ToLowerInvariant()) ||
                await _context.RegistrationRequests.AnyAsync(request =>
                    request.Status == "Pending" &&
                    request.EmployeeId.ToLower() == employeeId.ToLowerInvariant());
            if (employeeIdExists)
                errors[nameof(dto.EmployeeId)] =
                    ["This employee ID is already registered or has a pending request."];

            if (errors.Count > 0)
            {
                foreach (var error in errors)
                    ModelState.AddModelError(error.Key, error.Value[0]);
                return ValidationProblem(ModelState);
            }

            var request = new RegistrationRequest
            {
                FullName = dto.FullName,
                EmployeeId = employeeId,
                Department = department,
                Email = email,
                Username = username,
                RequestedRole = role,
                Status = "Pending"
            };

            request.PasswordHash =
                _passwordHasher.HashPassword(
                    new AppUser(),
                    dto.Password
                );

            _context.RegistrationRequests.Add(request);

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            try
            {
                await _emailSender.SendEmailAsync(
                    email,
                    "EcoNexus Registration Received",
                    $"""
                    <h2>Welcome to EcoNexus</h2>
                    <p>Hello {System.Net.WebUtility.HtmlEncode(dto.FullName)},</p>
                    <p>Your registration request for the role of
                    {System.Net.WebUtility.HtmlEncode(role)} has been received.</p>
                    <p>Your request is currently pending Administrator approval.</p>
                    <p>Username: {System.Net.WebUtility.HtmlEncode(username)}</p>
                    """
                );
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Registration notification email failed.");
                return StatusCode(503, new
                {
                    message = "Registration was saved, but its notification email could not be sent."
                });
            }

            return Ok(new
            {
                message = "Registration submitted. Await Administrator approval."
            });
        }

        // CHECK EXISTING USER DETAILS

        private async Task<bool> UserDetailsExist(
            RegisterRequestDto dto)
        {
            string email = dto.Email.Trim().ToLowerInvariant();
            string username = dto.Username.Trim().ToLowerInvariant();
            string employeeId = dto.EmployeeId.Trim().ToLowerInvariant();

            return await _context.AppUsers.AnyAsync(u =>
                u.Email.ToLower() == email ||
                u.Username.ToLower() == username ||
                u.EmployeeId.ToLower() == employeeId);
        }

        // LOGIN

        [AllowAnonymous]
        [HttpPost("login")]
        public async Task<IActionResult> Login(LoginRequestDto dto)
        {
            string username = dto.Username.Trim();

            var user = await _context.AppUsers.FirstOrDefaultAsync(
                u => u.Username.ToLower() == username.ToLower() ||
                     u.Email.ToLower() == username.ToLower()
            );

            if (user == null || !user.IsActive)
                return Unauthorized("Invalid username or password.");

            var verification =
                _passwordHasher.VerifyHashedPassword(
                    user,
                    user.PasswordHash,
                    dto.Password
                );

            if (verification == PasswordVerificationResult.Failed)
                return Unauthorized("Invalid username or password.");

            if (verification ==
                PasswordVerificationResult.SuccessRehashNeeded)
            {
                user.PasswordHash =
                    _passwordHasher.HashPassword(user, dto.Password);
            }

            user.LastLoginAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            return Ok(new AuthResponseDto
            {
                Token = GenerateJwtToken(user),
                Username = user.Username,
                AppUserId = user.AppUserId,
                FullName = user.FullName,
                Role = user.Role,
                Email = user.Email,
                IsPrimaryAdministrator = user.IsPrimaryAdministrator
            });
        }

        [Authorize(Roles = "Administrator")]
        [HttpGet("users")]
        public async Task<IActionResult> GetUsers()
        {
            var users = await _context.AppUsers
                .AsNoTracking()
                .OrderBy(user => user.FullName)
                .Select(user => new
                {
                    user.AppUserId,
                    user.FullName,
                    user.EmployeeId,
                    user.Department,
                    user.Email,
                    user.Username,
                    user.Role,
                    user.IsActive,
                    user.IsPrimaryAdministrator,
                    user.CreatedAt,
                    user.LastLoginAt
                })
                .ToListAsync();

            return Ok(users);
        }

        [Authorize(Roles = "Administrator")]
        [HttpPut("users/{id}/activation")]
        public async Task<IActionResult> SetAccountActivation(
            int id,
            AccountActivationDto dto)
        {
            var user = await _context.AppUsers.FindAsync(id);

            if (user == null)
                return NotFound(new { message = "Account not found." });

            var actorId = GetCurrentUserId();
            if (user.IsPrimaryAdministrator && actorId == user.AppUserId &&
                !dto.IsActive)
            {
                return Conflict(new
                {
                    message = "Transfer administrator ownership before deactivating this account."
                });
            }

            if (user.Role == "Administrator" && user.IsActive && !dto.IsActive)
            {
                var activeAdministratorCount = await _context.AppUsers
                    .CountAsync(account =>
                        account.Role == "Administrator" && account.IsActive);

                if (activeAdministratorCount <= 1)
                    return Conflict(new
                    {
                        message = "At least one active Administrator must remain."
                    });
            }

            if (user.IsActive == dto.IsActive)
                return Ok(new { user.AppUserId, user.IsActive });

            user.IsActive = dto.IsActive;
            await _context.SaveChangesAsync();

            try
            {
                await _emailSender.SendEmailAsync(
                    user.Email,
                    dto.IsActive
                        ? "EcoNexus Account Activated"
                        : "EcoNexus Account Deactivated",
                    dto.IsActive
                        ? $"<p>Hello {System.Net.WebUtility.HtmlEncode(user.FullName)},</p><p>Your EcoNexus account has been activated. You can now sign in.</p>"
                        : $"<p>Hello {System.Net.WebUtility.HtmlEncode(user.FullName)},</p><p>Your EcoNexus account has been deactivated. Contact an Administrator if you believe this is an error.</p>");
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Account activation notification failed for user {UserId}.",
                    id);
                return StatusCode(503, new
                {
                    message = "Account status was updated, but its notification email could not be sent."
                });
            }

            return Ok(new { user.AppUserId, user.IsActive });
        }

        [Authorize(Roles = "Administrator")]
        [HttpPost("transfer-ownership")]
        public async Task<IActionResult> TransferAdministratorOwnership(
            TransferAdministratorOwnershipDto dto)
        {
            await using var transaction =
                await _context.Database.BeginTransactionAsync(
                    System.Data.IsolationLevel.Serializable);

            var currentUser = await _context.AppUsers.FindAsync(GetCurrentUserId());

            if (currentUser == null ||
                !currentUser.IsActive ||
                !currentUser.IsPrimaryAdministrator)
            {
                await transaction.RollbackAsync();
                return Forbid();
            }

            var newOwner = await _context.AppUsers.FirstOrDefaultAsync(user =>
                user.AppUserId == dto.NewOwnerId &&
                user.Role == "Administrator" &&
                user.IsActive);

            if (newOwner == null)
            {
                await transaction.RollbackAsync();
                return BadRequest(new
                {
                    message = "The new owner must be an active Administrator."
                });
            }

            if (newOwner.AppUserId == currentUser.AppUserId)
            {
                await transaction.RollbackAsync();
                return BadRequest(new
                {
                    message = "Select another active Administrator."
                });
            }

            currentUser.IsPrimaryAdministrator = false;
            newOwner.IsPrimaryAdministrator = true;
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            try
            {
                await _emailSender.SendEmailAsync(
                    currentUser.Email,
                    "EcoNexus Administrator Ownership Transferred",
                    "<p>Administrator ownership for EcoNexus has been transferred to another active Administrator.</p>");
                await _emailSender.SendEmailAsync(
                    newOwner.Email,
                    "EcoNexus Administrator Ownership",
                    "<p>You are now the primary Administrator for EcoNexus.</p>");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Administrator ownership transfer notification failed.");
                return StatusCode(503, new
                {
                    message = "Ownership was transferred, but a notification email could not be sent."
                });
            }

            return Ok(new
            {
                message = "Administrator ownership transferred successfully.",
                newOwner.AppUserId
            });
        }

        // JWT GENERATION

        private string GenerateJwtToken(AppUser user)
        {
            var key = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(
                    _configuration["Auth:JwtKey"]!
                )
            );

            var credentials = new SigningCredentials(
                key,
                SecurityAlgorithms.HmacSha256
            );

            var claims = new[]
            {
                new Claim(ClaimTypes.NameIdentifier,
                    user.AppUserId.ToString()),

                new Claim(ClaimTypes.Name, user.Username),

                new Claim(ClaimTypes.Email, user.Email),

                new Claim(ClaimTypes.Role, user.Role)
            };

            var token = new JwtSecurityToken(
                issuer: _configuration["Auth:Issuer"] ?? "EcoNexus",
                audience: _configuration["Auth:Audience"] ?? "EcoNexusUsers",
                claims: claims,
                expires: DateTime.UtcNow.AddHours(8),
                signingCredentials: credentials
            );

            return new JwtSecurityTokenHandler()
                .WriteToken(token);
        }

        // VIEW REGISTRATION REQUESTS

        [Authorize(Roles = "Administrator")]
        [HttpGet("registration-requests")]
        public async Task<IActionResult> GetRegistrationRequests()
        {
            var requests = await _context.RegistrationRequests
                .Where(r => r.Status == "Pending")
                .OrderByDescending(r => r.RequestedAt)
                .Select(r => new
                {
                    r.RegistrationRequestId,
                    r.FullName,
                    r.EmployeeId,
                    r.Department,
                    r.Email,
                    r.Username,
                    r.RequestedRole,
                    r.Status,
                    r.RequestedAt
                })
                .ToListAsync();

            return Ok(requests);
        }

        // APPROVE OR REJECT REGISTRATION

        [Authorize(Roles = "Administrator")]
        [HttpPost("registration-requests/{id}/review")]
        public async Task<IActionResult> ReviewRegistration(
            int id,
            ReviewRegistrationDto dto)
        {
            var request =
                await _context.RegistrationRequests.FindAsync(id);

            if (request == null)
                return NotFound("Registration request not found.");

            if (request.Status != "Pending")
                return BadRequest("This request has already been reviewed.");

            if (dto.Approve)
            {
                if (await _context.AppUsers.AnyAsync(u =>
                    u.Email.ToLower() == request.Email.ToLower() ||
                    u.Username.ToLower() == request.Username.ToLower() ||
                    u.EmployeeId.ToLower() == request.EmployeeId.ToLower()))
                {
                    return Conflict(
                        "An account with these details already exists."
                    );
                }

                var user = new AppUser
                {
                    FullName = request.FullName,
                    EmployeeId = request.EmployeeId,
                    Department = request.Department,
                    Email = request.Email,
                    Username = request.Username,
                    PasswordHash = request.PasswordHash,
                    Role = request.RequestedRole,
                    IsActive = true
                };

                _context.AppUsers.Add(user);

                request.Status = "Approved";
            }
            else
            {
                request.Status = "Rejected";
                request.RejectionReason =
                    dto.RejectionReason ?? "Request rejected by Administrator.";
            }

            request.ReviewedAt = DateTime.UtcNow;

            request.ReviewedByAdminId =
                int.Parse(User.FindFirstValue(
                    ClaimTypes.NameIdentifier)!
                );

            await _context.SaveChangesAsync();

            try
            {
                if (dto.Approve)
                {
                    await _emailSender.SendEmailAsync(
                        request.Email,
                        "EcoNexus Registration Approved",
                        $"""
                        <h2>Registration Approved</h2>
                        <p>Hello {System.Net.WebUtility.HtmlEncode(request.FullName)},</p>
                        <p>Your EcoNexus account has been approved.</p>
                        <p>Username: {System.Net.WebUtility.HtmlEncode(request.Username)}</p>
                        <p>You can now log in to EcoNexus.</p>
                        """
                    );
                }
                else
                {
                    await _emailSender.SendEmailAsync(
                        request.Email,
                        "EcoNexus Registration Update",
                        $"""
                        <h2>Registration Update</h2>
                        <p>Your registration request was not approved.</p>
                        <p>Reason: {System.Net.WebUtility.HtmlEncode(request.RejectionReason ?? "")}</p>
                        """
                    );
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Registration review notification failed for request {RequestId}.",
                    id);
                return StatusCode(503, new
                {
                    message = "The registration review was saved, but its notification email could not be sent."
                });
            }

            return Ok(new
            {
                message = dto.Approve
                    ? "Registration approved successfully."
                    : "Registration rejected."
            });
        }

        // FORGOT PASSWORD

        [AllowAnonymous]
        [HttpPost("forgot-password")]
        public async Task<IActionResult> ForgotPassword(
            ForgotPasswordDto dto)
        {
            string email = dto.Email.Trim().ToLowerInvariant();

            var user = await _context.AppUsers.FirstOrDefaultAsync(
                u => u.Email.ToLower() == email && u.IsActive
            );

            if (user != null)
            {
                var oldTokens = await _context.PasswordResetTokens
                    .Where(t => t.AppUserId == user.AppUserId &&
                                t.UsedAt == null)
                    .ToListAsync();

                foreach (var oldToken in oldTokens)
                    oldToken.UsedAt = DateTime.UtcNow;

                string rawToken = Convert.ToBase64String(
                    RandomNumberGenerator.GetBytes(32)
                );

                string tokenHash = Convert.ToHexString(
                    SHA256.HashData(Encoding.UTF8.GetBytes(rawToken))
                );

                var resetToken = new PasswordResetToken
                {
                    AppUserId = user.AppUserId,
                    TokenHash = tokenHash,
                    CreatedAt = DateTime.UtcNow,
                    ExpiresAt = DateTime.UtcNow.AddMinutes(30)
                };

                _context.PasswordResetTokens.Add(resetToken);

                await _context.SaveChangesAsync();

                string frontendUrl =
                    _configuration["App:FrontendUrl"]
                    ?? "http://localhost:4200";

                string resetLink =
                    $"{frontendUrl}/reset-password?token=" +
                    Uri.EscapeDataString(rawToken);

                try
                {
                    await _emailSender.SendEmailAsync(
                        user.Email,
                        "EcoNexus Password Reset",
                        $"""
                        <h2>Password Reset</h2>
                        <p>Hello {System.Net.WebUtility.HtmlEncode(user.FullName)},</p>
                        <p>Use the following link to reset your password.</p>
                        <a href="{resetLink}">Reset Password</a>
                        <p>This link expires in 30 minutes.</p>
                        """
                    );
                }
                catch (Exception ex)
                {
                    _logger.LogError(
                        ex,
                        "Password reset notification email failed for user {UserId}.",
                        user.AppUserId);
                    return StatusCode(503, new
                    {
                        message = "A reset request was created, but its email could not be sent. Please request a new link."
                    });
                }
            }

            return Ok(new
            {
                message = "If the account exists, password reset instructions will be sent."
            });
        }

        // RESET PASSWORD

        [AllowAnonymous]
        [HttpPost("reset-password")]
        public async Task<IActionResult> ResetPassword(
            ResetPasswordDto dto)
        {
            if (dto.NewPassword != dto.ConfirmPassword)
                return BadRequest("Passwords do not match.");

            string tokenHash = Convert.ToHexString(
                SHA256.HashData(
                    Encoding.UTF8.GetBytes(dto.Token)
                )
            );

            var resetToken =
                await _context.PasswordResetTokens
                    .Include(t => t.AppUser)
                    .FirstOrDefaultAsync(t =>
                        t.TokenHash == tokenHash &&
                        t.UsedAt == null &&
                        t.ExpiresAt > DateTime.UtcNow
                    );

            if (resetToken == null ||
                resetToken.AppUser == null ||
                !resetToken.AppUser.IsActive)
            {
                return BadRequest("Invalid or expired reset link.");
            }

            resetToken.AppUser.PasswordHash =
                _passwordHasher.HashPassword(
                    resetToken.AppUser,
                    dto.NewPassword
                );

            resetToken.UsedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            return Ok(new
            {
                message = "Password reset successfully."
            });
        }

        private int GetCurrentUserId()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            return int.TryParse(userId, out var parsedUserId)
                ? parsedUserId
                : 0;
        }
    }
}
