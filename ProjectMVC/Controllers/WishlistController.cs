using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using ProjectMVC.Models;
using ProjectMVC.Services;

namespace ProjectMVC.Controllers
{
    public class WishlistController : Controller
    {
        private readonly ApiService _apiService;

        public WishlistController(ApiService apiService)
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
            if (!IsLoggedIn()) return RedirectToAction("Login", "Account");

            var response = await _apiService.GetAsync<System.Collections.Generic.List<WishlistResponseViewModel>>("wishlist");
            var model = response.IsSuccess ? response.Data : new();

            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> Add(int productId)
        {
            if (!IsLoggedIn()) return RedirectToAction("Login", "Account");

            var response = await _apiService.PostAsync<object, object>($"wishlist/add?productId={productId}", new { });
            if (response.IsSuccess)
            {
                TempData["SuccessMessage"] = "Product added to wishlist!";
            }
            else
            {
                TempData["ErrorMessage"] = response.ErrorMessage ?? "Could not add product to wishlist.";
            }

            return RedirectToAction("Index");
        }

        [HttpPost]
        public async Task<IActionResult> Remove(int productId)
        {
            if (!IsLoggedIn()) return RedirectToAction("Login", "Account");

            var response = await _apiService.DeleteAsync<object>($"wishlist/{productId}");
            if (response.IsSuccess)
            {
                TempData["SuccessMessage"] = "Product removed from wishlist.";
            }
            else
            {
                TempData["ErrorMessage"] = response.ErrorMessage ?? "Could not remove product.";
            }

            return RedirectToAction("Index");
        }
    }
}
