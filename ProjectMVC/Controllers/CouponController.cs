using System;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using ProjectMVC.Models;
using ProjectMVC.Services;

namespace ProjectMVC.Controllers
{
    public class ValidateCouponRequest
    {
        public string Code { get; set; } = string.Empty;
        public decimal CartTotal { get; set; }
    }

    public class CouponController : Controller
    {
        private readonly ApiService _apiService;

        public CouponController(ApiService apiService)
        {
            _apiService = apiService;
        }

        [HttpPost]
        public async Task<IActionResult> ValidateCoupon([FromBody] ValidateCouponRequest request)
        {
            if (string.IsNullOrWhiteSpace(request?.Code))
            {
                return Json(new { success = false, message = "Please enter a coupon code." });
            }

            var payload = new
            {
                Code = request.Code.Trim(),
                CartTotal = request.CartTotal
            };

            var response = await _apiService.PostAsync<object, CouponValidateResponseViewModel>("coupons/validate", payload);
            if (response.IsSuccess && response.Data != null)
            {
                if (response.Data.IsValid)
                {
                    decimal finalTotal = Math.Max(0, request.CartTotal - response.Data.DiscountAmount);

                    // Store applied coupon in session
                    HttpContext.Session.SetString("AppliedCouponCode", response.Data.Code);
                    HttpContext.Session.SetString("AppliedDiscount", response.Data.DiscountAmount.ToString());
                    HttpContext.Session.SetString("AppliedDiscountAmount", response.Data.DiscountAmount.ToString());

                    return Json(new
                    {
                        success = true,
                        message = response.Data.Message,
                        code = response.Data.Code,
                        discountAmount = response.Data.DiscountAmount,
                        finalTotal = finalTotal
                    });
                }
                else
                {
                    return Json(new { success = false, message = response.Data.Message });
                }
            }

            return Json(new { success = false, message = response.ErrorMessage ?? "Invalid or expired coupon code." });
        }
    }
}
