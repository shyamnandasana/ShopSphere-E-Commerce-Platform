using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using ProjectMVC.Hubs;
using ProjectMVC.Models;
using ProjectMVC.Services;

namespace ProjectMVC.Controllers
{
    public class AdminController : Controller
    {
        private readonly ApiService _apiService;
        private readonly IHubContext<OrderHub> _hubContext;
        private readonly InvoicePdfService _invoicePdfService;

        public AdminController(ApiService apiService, IHubContext<OrderHub> hubContext, InvoicePdfService invoicePdfService)
        {
            _apiService = apiService;
            _hubContext = hubContext;
            _invoicePdfService = invoicePdfService;
        }

        private bool IsAdmin()
        {
            var role = HttpContext.Session.GetString("UserRole") 
                       ?? User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value;
            return !string.IsNullOrEmpty(role) && role.Equals("Admin", StringComparison.OrdinalIgnoreCase);
        }

        [HttpGet]
        public async Task<IActionResult> Dashboard()
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");

            var response = await _apiService.GetAsync<AdminDashboardViewModel>("admin/dashboard");
            var model = response.IsSuccess ? response.Data : new AdminDashboardViewModel();

            var chartsResponse = await _apiService.GetAsync<AdminDashboardChartsViewModel>("admin/dashboard-charts");
            ViewBag.DashboardCharts = chartsResponse.IsSuccess ? chartsResponse.Data : new AdminDashboardChartsViewModel();

            return View(model);
        }

        // --- MANAGE PRODUCTS ---
        [HttpGet]
        public async Task<IActionResult> Products(int? category, string? search, int page = 1)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");

            // Fetch categories for the filter dropdown
            var categoriesResponse = await _apiService.GetAsync<List<CategoryViewModel>>("categories");
            ViewBag.Categories = categoriesResponse.IsSuccess ? categoriesResponse.Data : new List<CategoryViewModel>();
            ViewBag.CurrentCategory = category;
            ViewBag.SearchTerm = search;

            var url = $"products?page={page}&pageSize=20";
            if (category.HasValue) url += $"&category={category.Value}";
            if (!string.IsNullOrEmpty(search)) url += $"&search={Uri.EscapeDataString(search)}";

            var response = await _apiService.GetAsync<ProductListWithPagingViewModel>(url);
            var model = response.IsSuccess ? response.Data : new ProductListWithPagingViewModel();

            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> CreateProduct()
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");

            var response = await _apiService.GetAsync<List<CategoryViewModel>>("categories");
            ViewBag.Categories = response.IsSuccess ? response.Data : new List<CategoryViewModel>();

            return View();
        }

        [HttpPost]
        public async Task<IActionResult> CreateProduct(ProductCreateViewModel model)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");

            if (model.ImageFile != null && model.ImageFile.Length > 0)
            {
                try
                {
                    var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "images", "products");
                    if (!Directory.Exists(uploadsFolder)) Directory.CreateDirectory(uploadsFolder);
                    var uniqueFileName = Guid.NewGuid().ToString().Substring(0, 8) + "_" + Path.GetFileName(model.ImageFile.FileName);
                    var filePath = Path.Combine(uploadsFolder, uniqueFileName);
                    using (var stream = new FileStream(filePath, FileMode.Create))
                    {
                        await model.ImageFile.CopyToAsync(stream);
                    }
                    model.ImageUrl = "/images/products/" + uniqueFileName;
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Image upload failed: {ex.Message}");
                }
            }

            if (!ModelState.IsValid)
            {
                var catResponse = await _apiService.GetAsync<List<CategoryViewModel>>("categories");
                ViewBag.Categories = catResponse.IsSuccess ? catResponse.Data : new List<CategoryViewModel>();
                return View(model);
            }

            var response = await _apiService.PostAsync<ProductCreateViewModel, ProductViewModel>("products", model);
            if (response.IsSuccess)
            {
                TempData["SuccessMessage"] = "Product created successfully!";
                return RedirectToAction("Products");
            }

            TempData["ErrorMessage"] = response.ErrorMessage ?? "Could not create product.";
            var categoriesResponse = await _apiService.GetAsync<List<CategoryViewModel>>("categories");
            ViewBag.Categories = categoriesResponse.IsSuccess ? categoriesResponse.Data : new List<CategoryViewModel>();
            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> EditProduct(int id)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");

            var pResponse = await _apiService.GetAsync<ProductViewModel>($"products/{id}");
            if (!pResponse.IsSuccess || pResponse.Data == null)
            {
                TempData["ErrorMessage"] = "Product not found.";
                return RedirectToAction("Products");
            }

            var catResponse = await _apiService.GetAsync<List<CategoryViewModel>>("categories");
            ViewBag.Categories = catResponse.IsSuccess ? catResponse.Data : new List<CategoryViewModel>();

            var model = new ProductCreateViewModel
            {
                CategoryId = pResponse.Data.CategoryId,
                Name = pResponse.Data.Name,
                Description = pResponse.Data.Description,
                Price = pResponse.Data.Price,
                DiscountPrice = pResponse.Data.DiscountPrice,
                Stock = pResponse.Data.Stock,
                ImageUrl = pResponse.Data.ImageUrl,
                Brand = pResponse.Data.Brand,
                IsActive = pResponse.Data.IsActive
            };

            ViewBag.ProductId = id;
            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> EditProduct(int id, ProductCreateViewModel model)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");

            if (model.ImageFile != null && model.ImageFile.Length > 0)
            {
                try
                {
                    var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "images", "products");
                    if (!Directory.Exists(uploadsFolder)) Directory.CreateDirectory(uploadsFolder);
                    var uniqueFileName = Guid.NewGuid().ToString().Substring(0, 8) + "_" + Path.GetFileName(model.ImageFile.FileName);
                    var filePath = Path.Combine(uploadsFolder, uniqueFileName);
                    using (var stream = new FileStream(filePath, FileMode.Create))
                    {
                        await model.ImageFile.CopyToAsync(stream);
                    }
                    model.ImageUrl = "/images/products/" + uniqueFileName;
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Image upload failed: {ex.Message}");
                }
            }

            if (!ModelState.IsValid)
            {
                var catResponse = await _apiService.GetAsync<List<CategoryViewModel>>("categories");
                ViewBag.Categories = catResponse.IsSuccess ? catResponse.Data : new List<CategoryViewModel>();
                ViewBag.ProductId = id;
                return View(model);
            }

            var response = await _apiService.PutAsync<ProductCreateViewModel, ProductViewModel>($"products/{id}", model);
            if (response.IsSuccess)
            {
                TempData["SuccessMessage"] = "Product updated successfully!";
                return RedirectToAction("Products");
            }

            TempData["ErrorMessage"] = response.ErrorMessage ?? "Could not update product.";
            var categoriesResponse = await _apiService.GetAsync<List<CategoryViewModel>>("categories");
            ViewBag.Categories = categoriesResponse.IsSuccess ? categoriesResponse.Data : new List<CategoryViewModel>();
            ViewBag.ProductId = id;
            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> DeleteProduct(int id)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");

            var response = await _apiService.DeleteAsync($"products/{id}");
            if (response.IsSuccess)
            {
                TempData["SuccessMessage"] = "Product deleted successfully.";
            }
            else
            {
                TempData["ErrorMessage"] = response.ErrorMessage ?? "Could not delete product.";
            }

            return RedirectToAction("Products");
        }

        // --- MANAGE ORDERS ---
        [HttpGet]
        public async Task<IActionResult> Orders(string? status = null)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");

            var url = "orders";
            if (!string.IsNullOrEmpty(status)) url += $"?status={status}";

            var response = await _apiService.GetAsync<List<OrderViewModel>>(url);
            var model = response.IsSuccess ? response.Data : new List<OrderViewModel>();

            ViewBag.CurrentStatusFilter = status;
            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> OrderDetails(int id)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");

            var response = await _apiService.GetAsync<OrderViewModel>($"orders/{id}");
            if (!response.IsSuccess || response.Data == null)
            {
                TempData["ErrorMessage"] = response.ErrorMessage ?? "Order not found.";
                return RedirectToAction("Orders");
            }

            return View(response.Data);
        }

        [HttpGet]
        public async Task<IActionResult> DownloadInvoice(int id)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");

            var response = await _apiService.GetAsync<OrderViewModel>($"orders/{id}");
            if (!response.IsSuccess || response.Data == null)
            {
                TempData["ErrorMessage"] = response.ErrorMessage ?? "Order not found.";
                return RedirectToAction("Orders");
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
                return RedirectToAction("OrderDetails", new { id });
            }
        }

        [HttpPost]
        public async Task<IActionResult> UpdateOrderStatus(int orderId, string status, string? trackingCourier = null, string? trackingNumber = null, string? returnUrl = null)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");

            var dto = new OrderUpdateStatusViewModel 
            { 
                Status = status,
                TrackingCourier = trackingCourier,
                TrackingNumber = trackingNumber
            };
            var response = await _apiService.PutAsync<OrderUpdateStatusViewModel, string>($"orders/{orderId}/status", dto);

            if (response.IsSuccess)
            {
                TempData["SuccessMessage"] = $"Order #{orderId} status updated to {status}.";

                // SignalR real-time broadcast to tracking page & notification bell
                await _hubContext.Clients.Group($"Order_{orderId}").SendAsync("OrderStatusUpdated", new { orderId, status });
                await _hubContext.Clients.All.SendAsync("NotificationReceived", new 
                { 
                    title = "Order Status Updated", 
                    message = $"Order #{orderId} status has been updated to: {status}.",
                    redirectUrl = $"/Order/Details/{orderId}"
                });
            }
            else
            {
                TempData["ErrorMessage"] = response.ErrorMessage ?? "Could not update order status.";
            }

            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }

            return RedirectToAction("Orders");
        }

        [HttpGet]
        public async Task<IActionResult> ExportOrdersCsv()
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");

            var response = await _apiService.GetAsync<List<OrderViewModel>>("orders");
            var orders = response.IsSuccess && response.Data != null ? response.Data : new List<OrderViewModel>();

            var sb = new StringBuilder();
            sb.AppendLine("OrderId,OrderDate,Customer,Email,TotalAmount,PaymentMethod,PaymentStatus,Status,ItemsCount,ShippingAddress");

            foreach (var o in orders)
            {
                var cleanAddr = (o.ShippingAddress ?? "").Replace(",", " ").Replace("\n", " ").Replace("\r", " ");
                sb.AppendLine($"{o.OrderId},{o.OrderDate:yyyy-MM-dd HH:mm},{o.UserFullName},{o.UserEmail},{o.TotalAmount:F2},{o.PaymentMethod},{o.PaymentStatus},{o.Status},{o.OrderItems?.Count ?? 0},\"{cleanAddr}\"");
            }

            byte[] bytes = Encoding.UTF8.GetBytes(sb.ToString());
            return File(bytes, "text/csv", $"ShopSphere_Orders_{DateTime.UtcNow:yyyyMMdd_HHmm}.csv");
        }

        [HttpGet]
        public async Task<IActionResult> ExportCustomersCsv()
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");

            var response = await _apiService.GetAsync<List<CustomerViewModel>>("admin/customers");
            var customers = response.IsSuccess && response.Data != null ? response.Data : new List<CustomerViewModel>();

            var sb = new StringBuilder();
            sb.AppendLine("UserId,FullName,Email,Phone,Role,Status,JoinedDate,TotalOrders,TotalSpent");

            foreach (var c in customers)
            {
                sb.AppendLine($"{c.UserId},{c.FullName},{c.Email},{c.PhoneNumber},{c.Role},{(c.IsActive ? "Active" : "Inactive")},{c.CreatedAt:yyyy-MM-dd},{c.TotalOrders},{c.TotalSpent:F2}");
            }

            byte[] bytes = Encoding.UTF8.GetBytes(sb.ToString());
            return File(bytes, "text/csv", $"ShopSphere_Customers_{DateTime.UtcNow:yyyyMMdd_HHmm}.csv");
        }

        [HttpPost]
        public async Task<IActionResult> UpdateOrderPaymentStatus(int orderId, string paymentStatus, string? returnUrl = null)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");

            var dto = new OrderUpdatePaymentStatusViewModel { PaymentStatus = paymentStatus };
            var response = await _apiService.PutAsync<OrderUpdatePaymentStatusViewModel, string>($"orders/{orderId}/payment-status", dto);

            if (response.IsSuccess)
            {
                TempData["SuccessMessage"] = $"Order #{orderId} payment status updated to {paymentStatus}.";

                // SignalR real-time broadcast
                await _hubContext.Clients.Group($"Order_{orderId}").SendAsync("PaymentStatusUpdated", new { orderId, paymentStatus });
                await _hubContext.Clients.All.SendAsync("NotificationReceived", new 
                { 
                    title = "Payment Status Updated", 
                    message = $"Order #{orderId} payment status has been updated to: {paymentStatus}.",
                    redirectUrl = $"/Order/Details/{orderId}"
                });
            }
            else
            {
                TempData["ErrorMessage"] = response.ErrorMessage ?? "Could not update payment status.";
            }

            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }

            return RedirectToAction("Orders");
        }

        // --- MANAGE COUPONS ---
        [HttpGet]
        public async Task<IActionResult> Coupons()
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");

            var response = await _apiService.GetAsync<List<CouponViewModel>>("coupons");
            var model = response.IsSuccess ? response.Data : new List<CouponViewModel>();

            return View(model);
        }

        [HttpGet]
        public IActionResult CreateCoupon()
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> CreateCoupon(CouponCreateViewModel model)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");

            if (!ModelState.IsValid) return View(model);

            var response = await _apiService.PostAsync<CouponCreateViewModel, CouponViewModel>("coupons", model);
            if (response.IsSuccess)
            {
                TempData["SuccessMessage"] = "Coupon created successfully!";
                return RedirectToAction("Coupons");
            }

            TempData["ErrorMessage"] = response.ErrorMessage ?? "Could not create coupon.";
            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> EditCoupon(int id)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");

            var response = await _apiService.GetAsync<CouponViewModel>($"coupons/{id}");
            if (!response.IsSuccess || response.Data == null)
            {
                TempData["ErrorMessage"] = response.ErrorMessage ?? "Coupon not found.";
                return RedirectToAction("Coupons");
            }

            var c = response.Data;
            var model = new CouponEditViewModel
            {
                CouponId = c.CouponId,
                Code = c.Code,
                Description = c.Description,
                DiscountType = c.DiscountType,
                DiscountValue = c.DiscountValue,
                MinOrderAmount = c.MinOrderAmount,
                MaxDiscount = c.MaxDiscount,
                UsageLimit = c.UsageLimit,
                ExpiryDate = c.ExpiryDate,
                IsActive = c.IsActive
            };

            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> EditCoupon(int id, CouponEditViewModel model)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");

            if (!ModelState.IsValid) return View(model);

            model.CouponId = id;
            var response = await _apiService.PutAsync<CouponEditViewModel, CouponViewModel>($"coupons/{id}", model);
            if (response.IsSuccess)
            {
                TempData["SuccessMessage"] = "Coupon updated successfully!";
                return RedirectToAction("Coupons");
            }

            TempData["ErrorMessage"] = response.ErrorMessage ?? "Could not update coupon.";
            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> NotifyCoupon(int id)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");

            var response = await _apiService.PostAsync<object, object>($"coupons/{id}/notify", new { });
            if (response.IsSuccess)
            {
                TempData["SuccessMessage"] = "Coupon notification broadcasted to all active customers!";
            }
            else
            {
                var err = response.ErrorMessage ?? "Could not broadcast coupon notification.";
                if (err.Contains("already given", StringComparison.OrdinalIgnoreCase) ||
                    err.Contains("already sent", StringComparison.OrdinalIgnoreCase))
                {
                    TempData["WarningMessage"] = err;
                }
                else
                {
                    TempData["ErrorMessage"] = err;
                }
            }

            return RedirectToAction("Coupons");
        }

        [HttpPost]
        public async Task<IActionResult> DeleteCoupon(int id)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");

            var response = await _apiService.DeleteAsync($"coupons/{id}");
            if (response.IsSuccess)
            {
                TempData["SuccessMessage"] = "Coupon deactivated successfully.";
            }
            else
            {
                TempData["ErrorMessage"] = response.ErrorMessage ?? "Could not deactivate coupon.";
            }

            return RedirectToAction("Coupons");
        }

        // --- MANAGE RETURNS ---
        [HttpGet]
        public async Task<IActionResult> Returns()
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");

            var response = await _apiService.GetAsync<List<ReturnResponseViewModel>>("returns");
            var model = response.IsSuccess ? response.Data : new List<ReturnResponseViewModel>();

            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> ResolveReturn(int returnId, string status, string? adminNote)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");

            var dto = new ReturnStatusUpdateViewModel { Status = status, AdminNote = adminNote };
            var response = await _apiService.PutAsync<ReturnStatusUpdateViewModel, string>($"returns/{returnId}/status", dto);

            if (response.IsSuccess)
            {
                TempData["SuccessMessage"] = $"Return request marked as {status}.";
                
                // If the return is approved, we trigger the payment refund call
                if (status.Equals("Approved", StringComparison.OrdinalIgnoreCase))
                {
                    var refundResponse = await _apiService.PostAsync<string, string>($"payment/refund/{returnId}", adminNote ?? "Approved by administrator");
                    if (refundResponse.IsSuccess)
                    {
                        TempData["SuccessMessage"] += " Razorpay refund initiated and payment record updated.";
                    }
                    else
                    {
                        TempData["ErrorMessage"] = "Return status updated, but Razorpay refund failed: " + refundResponse.ErrorMessage;
                    }
                }
            }
            else
            {
                TempData["ErrorMessage"] = response.ErrorMessage ?? "Could not resolve return request.";
            }

            return RedirectToAction("Returns");
        }

        // --- MANAGE CATEGORIES ---
        [HttpGet]
        public async Task<IActionResult> Categories()
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");

            var response = await _apiService.GetAsync<List<CategoryViewModel>>("categories");
            var model = response.IsSuccess ? response.Data : new List<CategoryViewModel>();

            return View(model);
        }

        [HttpGet]
        public IActionResult CreateCategory()
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> CreateCategory(CategoryViewModel model)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");

            if (!ModelState.IsValid) return View(model);

            var response = await _apiService.PostAsync<CategoryViewModel, CategoryViewModel>("categories", model);
            if (response.IsSuccess)
            {
                TempData["SuccessMessage"] = "Category created successfully!";
                return RedirectToAction("Categories");
            }

            TempData["ErrorMessage"] = response.ErrorMessage ?? "Could not create category.";
            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> EditCategory(int id)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");

            var response = await _apiService.GetAsync<CategoryViewModel>($"categories/{id}");
            if (!response.IsSuccess || response.Data == null)
            {
                TempData["ErrorMessage"] = "Category not found.";
                return RedirectToAction("Categories");
            }

            return View(response.Data);
        }

        [HttpPost]
        public async Task<IActionResult> EditCategory(int id, CategoryViewModel model)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");

            if (!ModelState.IsValid) return View(model);

            var response = await _apiService.PutAsync<CategoryViewModel, CategoryViewModel>($"categories/{id}", model);
            if (response.IsSuccess)
            {
                TempData["SuccessMessage"] = "Category updated successfully!";
                return RedirectToAction("Categories");
            }

            TempData["ErrorMessage"] = response.ErrorMessage ?? "Could not update category.";
            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> DeleteCategory(int id)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");

            var response = await _apiService.DeleteAsync($"categories/{id}");
            if (response.IsSuccess)
            {
                TempData["SuccessMessage"] = "Category deactivated successfully.";
            }
            else
            {
                TempData["ErrorMessage"] = response.ErrorMessage ?? "Could not deactivate category.";
            }

            return RedirectToAction("Categories");
        }

        // --- CUSTOMER MANAGEMENT ---
        [HttpGet]
        public async Task<IActionResult> Customers(string? search)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");

            ViewBag.SearchTerm = search;
            var url = "admin/customers";
            if (!string.IsNullOrWhiteSpace(search))
            {
                url += $"?search={Uri.EscapeDataString(search.Trim())}";
            }

            var response = await _apiService.GetAsync<List<CustomerViewModel>>(url);
            var customers = response.IsSuccess && response.Data != null ? response.Data : new List<CustomerViewModel>();

            return View(customers);
        }

        [HttpGet]
        public async Task<IActionResult> CustomerDetails(string id)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");

            var response = await _apiService.GetAsync<CustomerDetailsViewModel>($"admin/customers/{id}");
            if (!response.IsSuccess || response.Data == null)
            {
                TempData["ErrorMessage"] = "Customer details could not be found.";
                return RedirectToAction(nameof(Customers));
            }

            // Fetch active coupons so Admin can send a targeted coupon
            var couponRes = await _apiService.GetAsync<List<CouponViewModel>>("coupons");
            ViewBag.ActiveCoupons = couponRes.IsSuccess && couponRes.Data != null 
                ? couponRes.Data.Where(c => c.IsActive && c.ExpiryDate >= DateTime.UtcNow).ToList() 
                : new List<CouponViewModel>();

            return View(response.Data);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SendCouponToCustomer(int couponId, string userId)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");

            var response = await _apiService.PostAsync<object, object>($"coupons/{couponId}/notify-user/{userId}", new { });
            if (response.IsSuccess)
            {
                TempData["SuccessMessage"] = "Exclusive coupon offer sent directly to this customer!";
            }
            else
            {
                var err = response.ErrorMessage ?? "Failed to send coupon to customer.";
                if (err.Contains("already given", StringComparison.OrdinalIgnoreCase) ||
                    err.Contains("already sent", StringComparison.OrdinalIgnoreCase))
                {
                    TempData["WarningMessage"] = err;
                }
                else
                {
                    TempData["ErrorMessage"] = err;
                }
            }

            return RedirectToAction(nameof(CustomerDetails), new { id = userId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleCustomerStatus(string id)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");

            var response = await _apiService.PutAsync<object, string>($"admin/customers/{id}/toggle-status", new { });
            if (response.IsSuccess)
            {
                TempData["SuccessMessage"] = "Customer account status updated.";
            }
            else
            {
                TempData["ErrorMessage"] = response.ErrorMessage ?? "Failed to update customer status.";
            }

            return RedirectToAction(nameof(Customers));
        }

        // --- MANAGE CUSTOMER REVIEWS ---
        [HttpGet]
        public async Task<IActionResult> Reviews(string? search = null, int? rating = null, int? productId = null)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");

            var queryParams = new List<string>();
            if (!string.IsNullOrWhiteSpace(search)) queryParams.Add($"search={Uri.EscapeDataString(search.Trim())}");
            if (rating.HasValue) queryParams.Add($"rating={rating.Value}");
            if (productId.HasValue) queryParams.Add($"productId={productId.Value}");

            string url = "admin/reviews" + (queryParams.Count > 0 ? "?" + string.Join("&", queryParams) : "");
            var response = await _apiService.GetAsync<List<AdminReviewViewModel>>(url);
            var reviews = response.IsSuccess && response.Data != null ? response.Data : new List<AdminReviewViewModel>();

            var allReviewsResponse = await _apiService.GetAsync<List<AdminReviewViewModel>>("admin/reviews");
            var allReviews = allReviewsResponse.IsSuccess && allReviewsResponse.Data != null ? allReviewsResponse.Data : reviews;

            var model = new AdminManageReviewsViewModel
            {
                Reviews = reviews,
                TotalReviews = allReviews.Count,
                AverageRating = allReviews.Count > 0 ? Math.Round(allReviews.Average(r => r.Rating), 1) : 0.0,
                FiveStarCount = allReviews.Count(r => r.Rating == 5),
                FourStarCount = allReviews.Count(r => r.Rating == 4),
                ThreeStarCount = allReviews.Count(r => r.Rating == 3),
                TwoStarCount = allReviews.Count(r => r.Rating == 2),
                OneStarCount = allReviews.Count(r => r.Rating == 1),
                Search = search,
                RatingFilter = rating
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteReview(int reviewId, string? returnUrl = null)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");

            var response = await _apiService.DeleteAsync<object>($"admin/reviews/{reviewId}");
            if (response.IsSuccess)
            {
                TempData["SuccessMessage"] = "Review removed successfully and product rating recalculated.";
            }
            else
            {
                TempData["ErrorMessage"] = response.ErrorMessage ?? "Failed to delete review.";
            }

            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }

            return RedirectToAction(nameof(Reviews));
        }
    }
}
