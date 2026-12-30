using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using ProjectMVC.Models;
using ProjectMVC.Services;

namespace ProjectMVC.Controllers
{
    public class PaymentController : Controller
    {
        private readonly PaymentApiService _paymentApiService;
        private readonly ApiService _apiService;

        public PaymentController(PaymentApiService paymentApiService, ApiService apiService)
        {
            _paymentApiService = paymentApiService;
            _apiService = apiService;
        }

        private bool IsLoggedIn()
        {
            return !string.IsNullOrEmpty(HttpContext.Session.GetString("JWToken")) || (User.Identity?.IsAuthenticated == true);
        }

        [HttpGet]
        public async Task<IActionResult> Pay(int orderId)
        {
            if (!IsLoggedIn()) return RedirectToAction("Login", "Account");

            // Fetch payment order details from backend
            var req = new PaymentCreateOrderViewModel { OrderId = orderId };
            var response = await _paymentApiService.CreatePaymentOrderAsync(req);

            if (!response.IsSuccess || response.Data == null)
            {
                TempData["ErrorMessage"] = response.ErrorMessage ?? "Could not initiate payment. Order may not exist.";
                return RedirectToAction("MyOrders", "Order");
            }

            // Retrieve user details to populate Razorpay prefill form
            ViewBag.UserEmail = HttpContext.Session.GetString("UserEmail") ?? "";
            ViewBag.UserFullName = HttpContext.Session.GetString("UserFullName") ?? "";

            return View(response.Data);
        }

        [HttpPost]
        public async Task<IActionResult> Verify(string razorpay_order_id, string razorpay_payment_id, string razorpay_signature, int orderId)
        {
            if (!IsLoggedIn()) return RedirectToAction("Login", "Account");

            var dto = new PaymentVerifyViewModel
            {
                RazorpayOrderId = razorpay_order_id,
                RazorpayPaymentId = razorpay_payment_id,
                RazorpaySignature = razorpay_signature
            };

            var response = await _paymentApiService.VerifyPaymentAsync(dto);
            if (response.IsSuccess)
            {
                TempData["SuccessMessage"] = "Payment captured successfully. Your order is confirmed!";
                return RedirectToAction("Success", "Order", new { id = orderId });
            }

            TempData["ErrorMessage"] = response.ErrorMessage ?? "Payment verification failed.";
            return RedirectToAction("Details", "Order", new { id = orderId });
        }
    }
}
