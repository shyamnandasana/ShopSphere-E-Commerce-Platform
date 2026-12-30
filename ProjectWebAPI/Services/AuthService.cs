using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using ProjectWebAPI.Data;
using ProjectWebAPI.DTOs;
using ProjectWebAPI.Helpers;
using ProjectWebAPI.Models;

using Microsoft.Extensions.Caching.Memory;

namespace ProjectWebAPI.Services
{
    public class AuthService
    {
        private readonly AppDbContext _context;
        private readonly JwtHelper _jwtHelper;
        private readonly IEmailService _emailService;
        private readonly IMemoryCache _cache;

        public AuthService(AppDbContext context, JwtHelper jwtHelper, IEmailService emailService, IMemoryCache cache)
        {
            _context = context;
            _jwtHelper = jwtHelper;
            _emailService = emailService;
            _cache = cache;
        }

        public async Task<(bool Success, string Message)> SendRegistrationOtpAsync(string email)
        {
            if (string.IsNullOrWhiteSpace(email))
            {
                return (false, "Please provide a valid email address.");
            }

            email = email.Trim().ToLower();

            // Validate format
            if (!System.Text.RegularExpressions.Regex.IsMatch(email, @"^[a-zA-Z0-9._%+-]+@[a-zA-Z0-9.-]+\.[a-zA-Z]{2,}$"))
            {
                return (false, "Please provide a valid email format.");
            }

            // Check if already registered
            if (await _context.Users.AnyAsync(u => u.Email.ToLower() == email))
            {
                return (false, "An account with this email already exists. Please login instead.");
            }

            // Generate 6-digit OTP
            var otp = Random.Shared.Next(100000, 999999).ToString();
            var cacheKey = $"REG_OTP_{email}";

            // Cache for 10 minutes
            _cache.Set(cacheKey, otp, TimeSpan.FromMinutes(10));

            // Send Email via Brevo
            var emailSent = await _emailService.SendOtpEmailAsync(email, otp, "Account Registration");
            if (!emailSent)
            {
                return (false, "Could not deliver OTP email. Please ensure your Brevo SMTP settings are active or try again.");
            }

            return (true, "A 6-digit OTP code has been sent to your email address.");
        }

        public (bool Success, string Message) VerifyRegistrationOtp(string email, string otpCode)
        {
            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(otpCode))
            {
                return (false, "Email and OTP code are required.");
            }

            var cacheKey = $"REG_OTP_{email.Trim().ToLower()}";
            if (!_cache.TryGetValue<string>(cacheKey, out var expectedOtp) || expectedOtp != otpCode.Trim())
            {
                return (false, "Invalid or expired OTP. Please check the code or request a new one.");
            }

            return (true, "OTP verified successfully.");
        }

        public async Task<AuthResponseDto?> RegisterAsync(RegisterDto dto)
        {
            if (dto == null) return null;

            // Trim email & phone number
            dto.Email = dto.Email?.Trim() ?? string.Empty;
            dto.PhoneNumber = dto.PhoneNumber?.Trim();

            // Validate email format
            if (string.IsNullOrWhiteSpace(dto.Email) || 
                !System.Text.RegularExpressions.Regex.IsMatch(dto.Email, @"^[a-zA-Z0-9._%+-]+@[a-zA-Z0-9.-]+\.[a-zA-Z]{2,}$"))
            {
                return null;
            }

            // Validate phone number format (10 digits)
            if (string.IsNullOrWhiteSpace(dto.PhoneNumber) || 
                !System.Text.RegularExpressions.Regex.IsMatch(dto.PhoneNumber, @"^[6-9]\d{9}$"))
            {
                return null;
            }

            // Check if email already exists (case-insensitive)
            if (await _context.Users.AnyAsync(u => u.Email.ToLower() == dto.Email.ToLower()))
            {
                return null;
            }

            // Verify OTP
            var cacheKey = $"REG_OTP_{dto.Email.Trim().ToLower()}";
            if (!_cache.TryGetValue<string>(cacheKey, out var expectedOtp) || expectedOtp != dto.OtpCode?.Trim())
            {
                throw new InvalidOperationException("Invalid or expired OTP. Please verify your email first.");
            }

            // Clear OTP once successfully used
            _cache.Remove(cacheKey);

            // Create new User object
            var user = new User
            {
                UserId = Guid.NewGuid().ToString(),
                FullName = dto.FullName?.Trim() ?? string.Empty,
                Email = dto.Email.ToLower(),
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password),
                PhoneNumber = dto.PhoneNumber?.Trim(),
                Role = "Customer", // Hardcoded security check: public registration only allows Customer role
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            _context.Users.Add(user);

            // Also create an empty Cart for the customer on registration
            if (user.Role.Equals("Customer", StringComparison.OrdinalIgnoreCase))
            {
                var cart = new Cart
                {
                    UserId = user.UserId,
                    CreatedAt = DateTime.UtcNow
                };
                _context.Carts.Add(cart);
            }

            await _context.SaveChangesAsync();

            // Send Welcome Email
            try
            {
                await _emailService.SendWelcomeEmailAsync(user.Email, user.FullName);
            }
            catch
            {
                // Ensure registration succeeds even if email provider encounters temporary network issues
            }

            var token = _jwtHelper.GenerateToken(user);

            return new AuthResponseDto
            {
                Token = token,
                UserId = user.UserId,
                Email = user.Email,
                FullName = user.FullName,
                Role = user.Role
            };
        }

        public async Task<AuthResponseDto?> LoginAsync(LoginDto dto)
        {
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == dto.Email && u.IsActive);
            if (user == null)
            {
                return null;
            }

            // Verify password using BCrypt
            if (!BCrypt.Net.BCrypt.Verify(dto.Password, user.PasswordHash))
            {
                return null;
            }

            var token = _jwtHelper.GenerateToken(user);

            return new AuthResponseDto
            {
                Token = token,
                UserId = user.UserId,
                Email = user.Email,
                FullName = user.FullName,
                Role = user.Role,
                IsNewUser = false
            };
        }

        public async Task<UserProfileDto?> GetUserProfileAsync(string userId)
        {
            var user = await _context.Users
                .Include(u => u.Orders)
                .Include(u => u.Addresses)
                .FirstOrDefaultAsync(u => u.UserId == userId && u.IsActive);

            if (user == null) return null;

            return new UserProfileDto
            {
                UserId = user.UserId,
                FullName = user.FullName,
                Email = user.Email,
                PhoneNumber = user.PhoneNumber,
                Role = user.Role,
                CreatedAt = user.CreatedAt,
                TotalOrders = user.Orders.Count,
                TotalSpent = user.Orders.Where(o => o.PaymentStatus == "Paid").Sum(o => (decimal?)o.TotalAmount) ?? 0m,
                TotalAddresses = user.Addresses.Count
            };
        }

        public async Task<UserProfileDto?> UpdateUserProfileAsync(string userId, UpdateProfileDto dto)
        {
            var user = await _context.Users
                .Include(u => u.Orders)
                .Include(u => u.Addresses)
                .FirstOrDefaultAsync(u => u.UserId == userId && u.IsActive);

            if (user == null) return null;

            user.FullName = dto.FullName.Trim();
            user.PhoneNumber = dto.PhoneNumber?.Trim();

            await _context.SaveChangesAsync();

            return await GetUserProfileAsync(userId);
        }

        public async Task<(bool Success, string Message)> ChangePasswordAsync(string userId, ChangePasswordDto dto)
        {
            var user = await _context.Users.FirstOrDefaultAsync(u => u.UserId == userId && u.IsActive);
            if (user == null) return (false, "User not found.");

            if (!BCrypt.Net.BCrypt.Verify(dto.CurrentPassword, user.PasswordHash))
            {
                return (false, "Current password does not match our records.");
            }

            user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.NewPassword);
            await _context.SaveChangesAsync();

            // Send Password Changed Security Alert Email
            try
            {
                await _emailService.SendPasswordChangedAlertAsync(user.Email, user.FullName);
            }
            catch
            {
            }

            return (true, "Password updated successfully.");
        }

        public async Task<(bool Success, string Message)> SendForgotPasswordOtpAsync(string email)
        {
            if (string.IsNullOrWhiteSpace(email))
            {
                return (false, "Please provide a valid email address.");
            }

            email = email.Trim().ToLower();

            // Validate format
            if (!System.Text.RegularExpressions.Regex.IsMatch(email, @"^[a-zA-Z0-9._%+-]+@[a-zA-Z0-9.-]+\.[a-zA-Z]{2,}$"))
            {
                return (false, "Please provide a valid email format.");
            }

            // Check if user exists and is active
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email.ToLower() == email && u.IsActive);
            if (user == null)
            {
                return (false, "No active account found with this email address.");
            }

            // Generate 6-digit OTP
            var otp = Random.Shared.Next(100000, 999999).ToString();
            var cacheKey = $"RESET_OTP_{email}";

            // Cache for 10 minutes
            _cache.Set(cacheKey, otp, TimeSpan.FromMinutes(10));

            // Send Email via EmailService
            var emailSent = await _emailService.SendOtpEmailAsync(email, otp, "Password Reset");
            if (!emailSent)
            {
                return (false, "Could not deliver OTP email. Please ensure your SMTP email settings are active or try again.");
            }

            return (true, "A 6-digit password reset code has been sent to your email address.");
        }

        public async Task<(bool Success, string Message)> ResetPasswordWithOtpAsync(ResetPasswordDto dto)
        {
            if (dto == null || string.IsNullOrWhiteSpace(dto.Email) || string.IsNullOrWhiteSpace(dto.OtpCode) || string.IsNullOrWhiteSpace(dto.NewPassword))
            {
                return (false, "All fields are required.");
            }

            var email = dto.Email.Trim().ToLower();
            var cacheKey = $"RESET_OTP_{email}";

            if (!_cache.TryGetValue<string>(cacheKey, out var expectedOtp) || expectedOtp != dto.OtpCode.Trim())
            {
                return (false, "Invalid or expired OTP code. Please request a new code.");
            }

            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email.ToLower() == email && u.IsActive);
            if (user == null)
            {
                return (false, "No active user account found.");
            }

            user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.NewPassword);
            await _context.SaveChangesAsync();

            // Invalidate OTP immediately
            _cache.Remove(cacheKey);

            // Send Security alert
            try
            {
                await _emailService.SendPasswordChangedAlertAsync(user.Email, user.FullName);
            }
            catch
            {
            }

            return (true, "Password has been reset successfully. You can now login with your new password.");
        }
    }
}
