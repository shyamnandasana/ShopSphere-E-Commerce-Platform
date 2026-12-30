using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using ProjectMVC.Models;
using ProjectMVC.Services;

namespace ProjectMVC.Controllers
{
    public class AccountController : Controller
    {
        private readonly AuthApiService _authApiService;
        private readonly IEmailService _emailService;

        public AccountController(AuthApiService authApiService, IEmailService emailService)
        {
            _authApiService = authApiService;
            _emailService = emailService;
        }

        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            ViewBag.ReturnUrl = returnUrl;
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
        {
            if (!ModelState.IsValid) return View(model);

            var response = await _authApiService.LoginAsync(model);
            if (response.IsSuccess && response.Data != null)
            {
                // Set Session variables
                SetUserSession(response.Data);

                // Sign in with Cookie scheme
                await SignInUserCookie(response.Data);

                if (response.Data.Role.Equals("Admin", StringComparison.OrdinalIgnoreCase))
                {
                    return RedirectToAction("Dashboard", "Admin");
                }

                if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                {
                    return Redirect(returnUrl);
                }

                return RedirectToAction("Index", "Home");
            }

            ModelState.AddModelError("", response.ErrorMessage ?? "Invalid login attempt.");
            return View(model);
        }

        [HttpGet]
        public IActionResult ForgotPassword()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> SendForgotPasswordOtp([FromBody] SendOtpViewModel req)
        {
            if (string.IsNullOrWhiteSpace(req?.Email))
            {
                return Json(new { success = false, message = "Please enter an email address first." });
            }

            var response = await _authApiService.SendForgotPasswordOtpAsync(req.Email.Trim());
            return Json(new { success = response.IsSuccess, message = response.IsSuccess ? "A 6-digit password reset OTP has been sent to your email." : (response.ErrorMessage ?? "Failed to send OTP.") });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ForgotPassword(ForgotPasswordViewModel model)
        {
            if (!ModelState.IsValid) return View(model);

            var response = await _authApiService.ResetPasswordWithOtpAsync(model);
            if (response.IsSuccess)
            {
                TempData["SuccessMessage"] = "Your password has been reset successfully! Please sign in with your new password.";
                return RedirectToAction("Login");
            }

            ModelState.AddModelError("", response.ErrorMessage ?? "Failed to reset password. Please verify your OTP code.");
            return View(model);
        }

        [HttpGet]
        public IActionResult Register()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> SendRegistrationOtp([FromBody] SendOtpViewModel req)
        {
            if (string.IsNullOrWhiteSpace(req?.Email))
            {
                return Json(new { success = false, message = "Please enter an email address first." });
            }

            var response = await _authApiService.SendOtpAsync(req.Email.Trim());
            return Json(new { success = response.IsSuccess, message = response.IsSuccess ? "A 6-digit OTP has been sent to your email." : (response.ErrorMessage ?? "Failed to send OTP.") });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            if (!ModelState.IsValid) return View(model);

            var response = await _authApiService.RegisterAsync(model);
            if (response.IsSuccess && response.Data != null)
            {
                // Set Session variables
                SetUserSession(response.Data);

                // Sign in with Cookie scheme
                await SignInUserCookie(response.Data);

                return RedirectToAction("Index", "Home");
            }

            ModelState.AddModelError("", response.ErrorMessage ?? "Registration failed.");
            return View(model);
        }



        [HttpGet]
        public async Task<IActionResult> Profile()
        {
            var token = HttpContext.Session.GetString("JWToken");
            if (string.IsNullOrEmpty(token) && User.Identity?.IsAuthenticated != true)
            {
                return RedirectToAction("Login", "Account", new { returnUrl = Url.Action("Profile", "Account") });
            }

            var response = await _authApiService.GetProfileAsync();
            if (!response.IsSuccess || response.Data == null)
            {
                TempData["ErrorMessage"] = response.ErrorMessage ?? "Could not load user profile.";
                return RedirectToAction("Index", "Home");
            }

            return View(response.Data);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateProfile(UpdateProfileViewModel model)
        {
            var token = HttpContext.Session.GetString("JWToken");
            if (string.IsNullOrEmpty(token) && User.Identity?.IsAuthenticated != true)
            {
                return RedirectToAction("Login", "Account");
            }

            if (!ModelState.IsValid)
            {
                TempData["ErrorMessage"] = "Please fill in all profile fields correctly.";
                return RedirectToAction("Profile");
            }

            var response = await _authApiService.UpdateProfileAsync(model);
            if (response.IsSuccess && response.Data != null)
            {
                HttpContext.Session.SetString("UserFullName", response.Data.FullName);
                TempData["SuccessMessage"] = "Profile updated successfully!";
            }
            else
            {
                TempData["ErrorMessage"] = response.ErrorMessage ?? "Could not update profile.";
            }

            return RedirectToAction("Profile");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
        {
            var token = HttpContext.Session.GetString("JWToken");
            if (string.IsNullOrEmpty(token) && User.Identity?.IsAuthenticated != true)
            {
                return RedirectToAction("Login", "Account");
            }

            if (!ModelState.IsValid)
            {
                TempData["ErrorMessage"] = "Please check password requirements.";
                return RedirectToAction("Profile");
            }

            var response = await _authApiService.ChangePasswordAsync(model);
            if (response.IsSuccess)
            {
                TempData["SuccessMessage"] = "Password changed successfully! Please keep it secure.";
            }
            else
            {
                TempData["ErrorMessage"] = response.ErrorMessage ?? "Could not change password. Verify your current password.";
            }

            return RedirectToAction("Profile");
        }

        [HttpGet]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            HttpContext.Session.Clear();
            return RedirectToAction("Login");
        }

        private void SetUserSession(AuthResponseViewModel data)
        {
            HttpContext.Session.SetString("JWToken", data.Token);
            HttpContext.Session.SetString("UserId", data.UserId);
            HttpContext.Session.SetString("UserEmail", data.Email);
            HttpContext.Session.SetString("UserFullName", data.FullName);
            HttpContext.Session.SetString("UserRole", data.Role);
        }

        private async Task SignInUserCookie(AuthResponseViewModel data)
        {
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, data.UserId),
                new Claim("UserId", data.UserId),
                new Claim(ClaimTypes.Name, data.FullName),
                new Claim(ClaimTypes.Email, data.Email),
                new Claim(ClaimTypes.Role, data.Role),
                new Claim("JWToken", data.Token)
            };

            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            var principal = new ClaimsPrincipal(identity);

            var authProperties = new AuthenticationProperties
            {
                IsPersistent = true,
                ExpiresUtc = DateTimeOffset.UtcNow.AddDays(7),
                AllowRefresh = true
            };

            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal, authProperties);
        }
    }
}
