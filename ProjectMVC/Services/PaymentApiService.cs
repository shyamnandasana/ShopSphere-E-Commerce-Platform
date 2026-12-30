using System.Threading.Tasks;
using ProjectMVC.Models;

namespace ProjectMVC.Services
{
    public class PaymentApiService
    {
        private readonly ApiService _apiService;

        public PaymentApiService(ApiService apiService)
        {
            _apiService = apiService;
        }

        public async Task<ApiResponse<RazorpayOrderResponseViewModel>> CreatePaymentOrderAsync(PaymentCreateOrderViewModel model)
        {
            return await _apiService.PostAsync<PaymentCreateOrderViewModel, RazorpayOrderResponseViewModel>("payment/create-order", model);
        }

        public async Task<ApiResponse<string>> VerifyPaymentAsync(PaymentVerifyViewModel model)
        {
            return await _apiService.PostAsync<PaymentVerifyViewModel, string>("payment/verify", model);
        }
    }
}
