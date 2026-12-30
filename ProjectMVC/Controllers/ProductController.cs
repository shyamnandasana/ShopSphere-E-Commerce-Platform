using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using ProjectMVC.Models;
using ProjectMVC.Services;

namespace ProjectMVC.Controllers
{
    public class ProductController : Controller
    {
        private readonly ApiService _apiService;

        public ProductController(ApiService apiService)
        {
            _apiService = apiService;
        }

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var response = await _apiService.GetAsync<ProductViewModel>($"products/{id}");
            if (!response.IsSuccess || response.Data == null)
            {
                TempData["ErrorMessage"] = response.ErrorMessage ?? "Product not found.";
                return RedirectToAction("Index", "Home");
            }

            return View(response.Data);
        }

        [HttpPost]
        public async Task<IActionResult> AddReview(int id, ReviewCreateViewModel model)
        {
            var token = HttpContext.Session.GetString("JWToken");
            if (string.IsNullOrEmpty(token) && User.Identity?.IsAuthenticated != true)
            {
                return RedirectToAction("Login", "Account", new { returnUrl = Url.Action("Details", "Product", new { id }) });
            }

            if (!ModelState.IsValid)
            {
                TempData["ErrorMessage"] = "Invalid review data.";
                return RedirectToAction("Details", new { id });
            }

            var response = await _apiService.PostAsync<ReviewCreateViewModel, ReviewViewModel>($"products/{id}/reviews", model);
            if (response.IsSuccess)
            {
                TempData["SuccessMessage"] = "Review submitted successfully!";
            }
            else
            {
                TempData["ErrorMessage"] = response.ErrorMessage ?? "Could not submit review.";
            }

            return RedirectToAction("Details", new { id });
        }
    }
}
