using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using ProjectWebAPI.DTOs;
using ProjectWebAPI.Services;

namespace ProjectWebAPI.Controllers
{
    [ApiController]
    [Route("api/auth")]
    public class AuthController : ControllerBase
    {
        private readonly AuthService _authService;

        public AuthController(AuthService authService)
        {
            _authService = authService;
        }

        [HttpPost("send-otp")]
        public async Task<IActionResult> SendOtp([FromBody] SendOtpDto dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            var (success, message) = await _authService.SendRegistrationOtpAsync(dto.Email);
            if (!success)
            {
                return BadRequest(new { message });
            }

            return Ok(new { success = true, message });
        }

        [HttpPost("verify-otp")]
        public IActionResult VerifyOtp([FromBody] VerifyOtpDto dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            var (success, message) = _authService.VerifyRegistrationOtp(dto.Email, dto.OtpCode);
            if (!success)
            {
                return BadRequest(new { message });
            }

            return Ok(new { success = true, message });
        }

        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] RegisterDto dto)
        {
            if (!ModelState.IsValid)
            {
                var firstError = System.Linq.Enumerable.FirstOrDefault(
                    ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage)
                ) ?? "Invalid registration data.";
                return BadRequest(new { message = firstError });
            }

            var result = await _authService.RegisterAsync(dto);
            if (result == null)
            {
                return BadRequest(new { message = "Registration failed. Please check your email address or account details. The email may already be registered or invalid." });
            }

            return Ok(result);
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginDto dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            var result = await _authService.LoginAsync(dto);
            if (result == null)
            {
                return Unauthorized(new { message = "Invalid email or password." });
            }

            return Ok(result);
        }

        [HttpGet("profile")]
        [Microsoft.AspNetCore.Authorization.Authorize]
        public async Task<IActionResult> GetProfile()
        {
            var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userId)) return Unauthorized();

            var profile = await _authService.GetUserProfileAsync(userId);
            if (profile == null) return NotFound(new { message = "User profile not found." });

            return Ok(profile);
        }

        [HttpPut("profile")]
        [Microsoft.AspNetCore.Authorization.Authorize]
        public async Task<IActionResult> UpdateProfile([FromBody] UpdateProfileDto dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userId)) return Unauthorized();

            var updated = await _authService.UpdateUserProfileAsync(userId, dto);
            if (updated == null) return NotFound(new { message = "User profile not found." });

            return Ok(updated);
        }

        [HttpPut("change-password")]
        [Microsoft.AspNetCore.Authorization.Authorize]
        public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordDto dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userId)) return Unauthorized();

            var result = await _authService.ChangePasswordAsync(userId, dto);
            if (!result.Success) return BadRequest(new { message = result.Message });

            return Ok(new { message = result.Message });
        }

        [HttpPost("forgot-password/send-otp")]
        public async Task<IActionResult> SendForgotPasswordOtp([FromBody] ForgotPasswordSendOtpDto dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            var (success, message) = await _authService.SendForgotPasswordOtpAsync(dto.Email);
            if (!success)
            {
                return BadRequest(new { message });
            }

            return Ok(new { success = true, message });
        }

        [HttpPost("forgot-password/reset")]
        public async Task<IActionResult> ResetPasswordWithOtp([FromBody] ResetPasswordDto dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            var (success, message) = await _authService.ResetPasswordWithOtpAsync(dto);
            if (!success)
            {
                return BadRequest(new { message });
            }

            return Ok(new { success = true, message });
        }
    }
}
