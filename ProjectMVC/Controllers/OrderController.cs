using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using ProjectMVC.Hubs;
using ProjectMVC.Models;
using ProjectMVC.Services;

namespace ProjectMVC.Controllers
{
    public class OrderController : Controller
    {
        private readonly ApiService _apiService;
        private readonly IHubContext<OrderHub> _hubContext;
        private readonly InvoicePdfService _invoicePdfService;

        public OrderController(ApiService apiService, IHubContext<OrderHub> hubContext, InvoicePdfService invoicePdfService)
        {
            _apiService = apiService;
            _hubContext = hubContext;
            _invoicePdfService = invoicePdfService;
        }

        private bool IsLoggedIn()
        {
            return !string.IsNullOrEmpty(HttpContext.Session.GetString("JWToken")) || (User.Identity?.IsAuthenticated == true);
        }

        [HttpGet]
        public async Task<IActionResult> Checkout()
        {
            if (!IsLoggedIn()) return RedirectToAction("Login", "Account");

            // Get cart to display summary
            var cartResponse = await _apiService.GetAsync<CartViewModel>("cart");
            if (!cartResponse.IsSuccess || cartResponse.Data == null || cartResponse.Data.CartItems.Count == 0)
            {
                TempData["ErrorMessage"] = "Your cart is empty. Add products before checkout.";
                return RedirectToAction("Index", "Cart");
            }

            var cart = cartResponse.Data;
            ViewBag.Cart = cart;

            var couponCode = HttpContext.Session.GetString("AppliedCouponCode");
            var discountString = HttpContext.Session.GetString("AppliedDiscount");
            
            decimal discount = 0;
            if (!string.IsNullOrEmpty(couponCode) && decimal.TryParse(discountString, out var parsedDiscount))
            {
                discount = parsedDiscount;
            }

            ViewBag.CouponCode = couponCode;
            ViewBag.Discount = discount;
            ViewBag.FinalTotal = Math.Max(0, cart.TotalAmount - discount);

            // Fetch user saved map addresses safely
            var addresses = new List<AddressViewModel>();
            try
            {
                var addressResponse = await _apiService.GetAsync<List<AddressViewModel>>("addresses/my-addresses");
                if (addressResponse.IsSuccess && addressResponse.Data != null)
                {
                    addresses = addressResponse.Data;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Could not load user addresses on checkout: {ex.Message}");
            }

            ViewBag.SavedAddresses = addresses;

            var defaultAddr = addresses.FirstOrDefault(a => a.IsDefault) ?? addresses.FirstOrDefault();

            var model = new OrderCreateViewModel
            {
                CouponCode = couponCode,
                ShippingAddress = defaultAddr != null && !string.IsNullOrEmpty(defaultAddr.FullAddress) ? $"{defaultAddr.FullAddress} (City: {defaultAddr.City}, PIN: {defaultAddr.PostalCode})" : "",
                PaymentMethod = "UPI" // Default online
            };

            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> Checkout(OrderCreateViewModel model)
        {
            if (!IsLoggedIn()) return RedirectToAction("Login", "Account");

            // Validate shipping address
            if (string.IsNullOrEmpty(model.ShippingAddress))
            {
                ModelState.AddModelError("ShippingAddress", "Shipping address is required.");
                // Reload cart
                var cartResponse = await _apiService.GetAsync<CartViewModel>("cart");
                ViewBag.Cart = cartResponse.Data;
                ViewBag.CouponCode = HttpContext.Session.GetString("AppliedCouponCode");
                ViewBag.Discount = decimal.TryParse(HttpContext.Session.GetString("AppliedDiscount"), out var d) ? d : 0;
                ViewBag.FinalTotal = cartResponse.Data?.TotalAmount - (ViewBag.Discount ?? 0);
                return View(model);
            }

            // Map frontend payment method to backend standard
            // Backend accepts: COD, UPI, Card, NetBanking
            string paymentMethod = model.PaymentMethod; // We will pass Razorpay payments as "UPI/Card"
            if (paymentMethod == "Online")
            {
                paymentMethod = "UPI"; // fallback placeholder
            }

            var apiDto = new OrderCreateViewModel
            {
                ShippingAddress = model.ShippingAddress,
                PaymentMethod = paymentMethod,
                Notes = model.Notes,
                CouponCode = HttpContext.Session.GetString("AppliedCouponCode")
            };

            var response = await _apiService.PostAsync<OrderCreateViewModel, OrderViewModel>("orders", apiDto);
            if (response.IsSuccess && response.Data != null)
            {
                // Clear coupon from session
                HttpContext.Session.Remove("AppliedCouponCode");
                HttpContext.Session.Remove("AppliedDiscount");

                TempData["SuccessMessage"] = "Order placed successfully!";

                // Real-time SignalR broadcast to Admin channel
                await _hubContext.Clients.Group("AdminChannel").SendAsync("NewOrderPlaced", new 
                { 
                    orderId = response.Data.OrderId,
                    customer = response.Data.UserFullName,
                    amount = response.Data.TotalAmount
                });

                if (model.PaymentMethod == "COD")
                {
                    return RedirectToAction("Success", new { id = response.Data.OrderId });
                }
                else
                {
                    // Redirect to payment gateway processing page
                    return RedirectToAction("Pay", "Payment", new { orderId = response.Data.OrderId });
                }
            }

            TempData["ErrorMessage"] = response.ErrorMessage ?? "Checkout failed. Please check stock and try again.";
            return RedirectToAction("Checkout");
        }

        [HttpGet]
        public async Task<IActionResult> MyOrders()
        {
            if (!IsLoggedIn()) return RedirectToAction("Login", "Account");

            var response = await _apiService.GetAsync<List<OrderViewModel>>("orders/my");
            var model = response.IsSuccess ? response.Data : new List<OrderViewModel>();

            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            if (!IsLoggedIn()) return RedirectToAction("Login", "Account");

            var response = await _apiService.GetAsync<OrderViewModel>($"orders/{id}");
            if (!response.IsSuccess || response.Data == null)
            {
                TempData["ErrorMessage"] = response.ErrorMessage ?? "Order not found.";
                return RedirectToAction("MyOrders");
            }

            // Check if there is already a return request filed
            var returnsResponse = await _apiService.GetAsync<List<ReturnResponseViewModel>>("returns/my");
            ViewBag.HasReturned = false;
            ViewBag.ReturnDetails = null;

            if (returnsResponse.IsSuccess && returnsResponse.Data != null)
            {
                var ret = returnsResponse.Data.Find(r => r.OrderId == id);
                if (ret != null)
                {
                    ViewBag.HasReturned = true;
                    ViewBag.ReturnDetails = ret;
                }
            }

            return View(response.Data);
        }

        [HttpGet]
        public IActionResult Success(int id)
        {
            ViewBag.OrderId = id;
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> CancelOrder(int id, string? reason)
        {
            if (!IsLoggedIn()) return RedirectToAction("Login", "Account");

            var dto = new CancelOrderViewModel { OrderId = id, Reason = reason };
            var response = await _apiService.PostAsync<CancelOrderViewModel, string>($"orders/{id}/cancel", dto);

            if (response.IsSuccess)
            {
                TempData["SuccessMessage"] = "Your order has been cancelled successfully. Restocking completed.";
            }
            else
            {
                TempData["ErrorMessage"] = response.ErrorMessage ?? "Could not cancel order. It may have already shipped.";
            }

            return RedirectToAction("Details", new { id });
        }

        [HttpPost]
        public async Task<IActionResult> RequestReturn(ReturnCreateViewModel model)
        {
            if (!IsLoggedIn()) return RedirectToAction("Login", "Account");

            var response = await _apiService.PostAsync<ReturnCreateViewModel, ReturnResponseViewModel>("returns", model);
            if (response.IsSuccess)
            {
                TempData["SuccessMessage"] = "Return request submitted successfully!";
            }
            else
            {
                TempData["ErrorMessage"] = response.ErrorMessage ?? "Could not submit return request.";
            }

            return RedirectToAction("Details", new { id = model.OrderId });
        }

        [HttpGet]
        public async Task<IActionResult> DownloadInvoice(int id)
        {
            if (!IsLoggedIn()) return RedirectToAction("Login", "Account");

            var response = await _apiService.GetAsync<OrderViewModel>($"orders/{id}");
            if (!response.IsSuccess || response.Data == null)
            {
                TempData["ErrorMessage"] = response.ErrorMessage ?? "Order not found.";
                return RedirectToAction("MyOrders");
            }

            try
            {
                byte[] pdfBytes = _invoicePdfService.GenerateInvoicePdf(response.Data);
                string fileName = $"Invoice_Order_{response.Data.OrderId}_{DateTime.Now:yyyyMMdd}.pdf";
                return File(pdfBytes, "application/pdf", fileName);
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"Could not generate invoice PDF: {ex.Message}";
                return RedirectToAction("Details", new { id });
            }
        }
    }
}
