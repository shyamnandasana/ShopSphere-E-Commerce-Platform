using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using ProjectMVC.Models;
using ProjectMVC.Services;

namespace ProjectMVC.Controllers
{
    public class CartController : Controller
    {
        private readonly ApiService _apiService;

        public CartController(ApiService apiService)
        {
            _apiService = apiService;
        }

        private bool IsLoggedIn()
        {
            return !string.IsNullOrEmpty(HttpContext.Session.GetString("JWToken")) || (User.Identity?.IsAuthenticated == true);
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            if (!IsLoggedIn()) return RedirectToAction("Login", "Account", new { returnUrl = Url.Action("Index", "Cart") });

            var response = await _apiService.GetAsync<CartViewModel>("cart");
            var model = response.IsSuccess ? response.Data : new CartViewModel();
            int currentCartCount = model?.CartItems?.Sum(x => x.Quantity) ?? 0;
            HttpContext.Session.SetInt32("CartCount", currentCartCount);

            // Handle applied coupon from checkout flow
            var couponCode = HttpContext.Session.GetString("AppliedCouponCode");
            var discountAmountString = HttpContext.Session.GetString("AppliedDiscount");
            
            if (!string.IsNullOrEmpty(couponCode) && decimal.TryParse(discountAmountString, out var discount))
            {
                ViewBag.CouponCode = couponCode;
                ViewBag.Discount = discount;
                ViewBag.FinalTotal = model.TotalAmount - discount;
            }
            else
            {
                ViewBag.CouponCode = null;
                ViewBag.Discount = 0m;
                ViewBag.FinalTotal = model.TotalAmount;
            }

            // Fetch all available coupons to display on the Cart page
            var availableCoupons = new List<CouponViewModel>();
            try
            {
                var couponResponse = await _apiService.GetAsync<List<CouponViewModel>>("coupons/available");
                if (couponResponse.IsSuccess && couponResponse.Data != null)
                {
                    availableCoupons = couponResponse.Data;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Could not load available coupons on cart page: {ex.Message}");
            }
            ViewBag.AvailableCoupons = availableCoupons;

            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> GetCount()
        {
            if (!IsLoggedIn()) return Json(new { count = 0 });

            var sessionCount = HttpContext.Session.GetInt32("CartCount");
            if (sessionCount.HasValue)
            {
                return Json(new { count = sessionCount.Value });
            }

            var response = await _apiService.GetAsync<CartViewModel>("cart");
            int count = response?.Data?.CartItems?.Sum(x => x.Quantity) ?? 0;
            HttpContext.Session.SetInt32("CartCount", count);
            return Json(new { count });
        }

        [HttpPost]
        public async Task<IActionResult> Add(int productId, int quantity = 1, string? returnUrl = null)
        {
            bool isAjax = Request.Headers["X-Requested-With"] == "XMLHttpRequest" ||
                          Request.Headers["Accept"].ToString().Contains("application/json");

            if (!IsLoggedIn())
            {
                if (isAjax)
                {
                    return Json(new
                    {
                        success = false,
                        requiresLogin = true,
                        redirectUrl = Url.Action("Login", "Account", new { returnUrl = returnUrl ?? Url.Action("Index", "Home") }),
                        message = "Please log in to add items to your cart."
                    });
                }
                return RedirectToAction("Login", "Account", new { returnUrl = returnUrl ?? Url.Action("Index", "Home") });
            }

            var dto = new AddToCartViewModel { ProductId = productId, Quantity = quantity };
            var response = await _apiService.PostAsync<AddToCartViewModel, CartViewModel>("cart/add", dto);

            int totalCount = 0;
            if (response.IsSuccess && response.Data?.CartItems != null)
            {
                totalCount = response.Data.CartItems.Sum(i => i.Quantity);
                HttpContext.Session.SetInt32("CartCount", totalCount);
            }

            if (isAjax)
            {
                if (response.IsSuccess)
                {
                    return Json(new
                    {
                        success = true,
                        message = "Item added to cart successfully!",
                        cartCount = totalCount
                    });
                }
                return Json(new
                {
                    success = false,
                    message = response.ErrorMessage ?? "Could not add product to cart."
                });
            }

            if (response.IsSuccess)
            {
                TempData["SuccessMessage"] = "Product added to cart successfully!";
            }
            else
            {
                TempData["ErrorMessage"] = response.ErrorMessage ?? "Could not add product to cart.";
            }

            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }

            return RedirectToAction("Index");
        }

        [HttpPost]
        public async Task<IActionResult> BuyNow(int productId, int quantity = 1)
        {
            if (!IsLoggedIn())
            {
                return RedirectToAction("Login", "Account", new { returnUrl = Url.Action("Index", "Cart") });
            }

            var dto = new AddToCartViewModel { ProductId = productId, Quantity = quantity };
            var response = await _apiService.PostAsync<AddToCartViewModel, CartViewModel>("cart/add", dto);

            if (response.IsSuccess)
            {
                TempData["SuccessMessage"] = "Proceeding to checkout with your item!";
            }
            else
            {
                TempData["ErrorMessage"] = response.ErrorMessage ?? "Could not add product to cart.";
            }

            return RedirectToAction("Index");
        }

        [HttpPost]
        public async Task<IActionResult> UpdateQuantity(int itemId, int quantity)
        {
            if (!IsLoggedIn()) return RedirectToAction("Login", "Account");

            var dto = new UpdateCartItemViewModel { Quantity = quantity };
            var response = await _apiService.PutAsync<UpdateCartItemViewModel, CartViewModel>($"cart/update/{itemId}", dto);

            if (!response.IsSuccess)
            {
                TempData["ErrorMessage"] = response.ErrorMessage ?? "Could not update quantity.";
            }

            // Clear old coupon on cart change to force revalidation
            RemoveCouponFromSession();

            return RedirectToAction("Index");
        }

        [HttpPost]
        public async Task<IActionResult> Remove(int itemId)
        {
            if (!IsLoggedIn()) return RedirectToAction("Login", "Account");

            var response = await _apiService.DeleteAsync<CartViewModel>($"cart/remove/{itemId}");

            if (!response.IsSuccess)
            {
                TempData["ErrorMessage"] = response.ErrorMessage ?? "Could not remove item.";
            }

            RemoveCouponFromSession();

            return RedirectToAction("Index");
        }

        [HttpPost]
        public async Task<IActionResult> Clear()
        {
            if (!IsLoggedIn()) return RedirectToAction("Login", "Account");

            var response = await _apiService.DeleteAsync("cart/clear");
            if (response.IsSuccess)
            {
                TempData["SuccessMessage"] = "Cart cleared.";
            }
            else
            {
                TempData["ErrorMessage"] = response.ErrorMessage ?? "Could not clear cart.";
            }

            RemoveCouponFromSession();

            return RedirectToAction("Index");
        }

        [HttpPost]
        public async Task<IActionResult> ApplyCoupon(string code, decimal cartTotal)
        {
            if (!IsLoggedIn()) return RedirectToAction("Login", "Account");

            if (string.IsNullOrEmpty(code))
            {
                TempData["ErrorMessage"] = "Please enter a coupon code.";
                return RedirectToAction("Index");
            }

            var dto = new CouponValidateViewModel { Code = code, CartTotal = cartTotal };
            var response = await _apiService.PostAsync<CouponValidateViewModel, CouponValidateResponseViewModel>("coupons/validate", dto);

            if (response.IsSuccess && response.Data != null && response.Data.IsValid)
            {
                HttpContext.Session.SetString("AppliedCouponCode", response.Data.Code);
                HttpContext.Session.SetString("AppliedDiscount", response.Data.DiscountAmount.ToString());
                TempData["SuccessMessage"] = response.Data.Message;
            }
            else
            {
                RemoveCouponFromSession();
                TempData["ErrorMessage"] = response.ErrorMessage ?? response.Data?.Message ?? "Invalid coupon code.";
            }

            return RedirectToAction("Index");
        }

        [HttpPost]
        public IActionResult RemoveCoupon()
        {
            RemoveCouponFromSession();
            TempData["SuccessMessage"] = "Coupon removed.";
            return RedirectToAction("Index");
        }

        private void RemoveCouponFromSession()
        {
            HttpContext.Session.Remove("AppliedCouponCode");
            HttpContext.Session.Remove("AppliedDiscount");
        }
    }
}
