using System.Threading.Tasks;
using ProjectMVC.Models;

namespace ProjectMVC.Services
{
    public class AuthApiService
    {
        private readonly ApiService _apiService;

        public AuthApiService(ApiService apiService)
        {
            _apiService = apiService;
        }

        public async Task<ApiResponse<AuthResponseViewModel>> LoginAsync(LoginViewModel model)
        {
            return await _apiService.PostAsync<LoginViewModel, AuthResponseViewModel>("auth/login", model);
        }

        public async Task<ApiResponse<object>> SendOtpAsync(string email)
        {
            return await _apiService.PostAsync<object, object>("auth/send-otp", new { email, purpose = "Account Registration" });
        }

        public async Task<ApiResponse<object>> SendForgotPasswordOtpAsync(string email)
        {
            return await _apiService.PostAsync<object, object>("auth/forgot-password/send-otp", new { email });
        }

        public async Task<ApiResponse<object>> ResetPasswordWithOtpAsync(ForgotPasswordViewModel model)
        {
            return await _apiService.PostAsync<object, object>("auth/forgot-password/reset", new
            {
                email = model.Email,
                otpCode = model.OtpCode,
                newPassword = model.NewPassword
            });
        }

        public async Task<ApiResponse<object>> VerifyOtpAsync(string email, string otpCode)
        {
            return await _apiService.PostAsync<object, object>("auth/verify-otp", new { email, otpCode });
        }

        public async Task<ApiResponse<AuthResponseViewModel>> RegisterAsync(RegisterViewModel model)
        {
            return await _apiService.PostAsync<RegisterViewModel, AuthResponseViewModel>("auth/register", model);
        }

        public async Task<ApiResponse<UserProfileViewModel>> GetProfileAsync()
        {
            return await _apiService.GetAsync<UserProfileViewModel>("auth/profile");
        }

        public async Task<ApiResponse<UserProfileViewModel>> UpdateProfileAsync(UpdateProfileViewModel model)
        {
            return await _apiService.PutAsync<UpdateProfileViewModel, UserProfileViewModel>("auth/profile", model);
        }

        public async Task<ApiResponse<string>> ChangePasswordAsync(ChangePasswordViewModel model)
        {
            return await _apiService.PutAsync<object, string>("auth/change-password", new
            {
                currentPassword = model.CurrentPassword,
                newPassword = model.NewPassword
            });
        }
    }
}
