using System.Diagnostics;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using ProjectMVC.Models;
using ProjectMVC.Services;

namespace ProjectMVC.Controllers
{
    public class HomeController : Controller
    {
        private readonly ApiService _apiService;

        public HomeController(ApiService apiService)
        {
            _apiService = apiService;
        }

        public async Task<IActionResult> Index(string? search, int? category, string? sortBy = null, decimal? minPrice = null, decimal? maxPrice = null, bool? inStockOnly = null, int page = 1)
        {
            int pageSize = 8; // Clean grid layout for listing pages
            
            // Get categories for sidebar/nav
            var categoriesResponse = await _apiService.GetAsync<System.Collections.Generic.List<CategoryViewModel>>("categories");
            var categories = categoriesResponse.IsSuccess && categoriesResponse.Data != null ? categoriesResponse.Data : new System.Collections.Generic.List<CategoryViewModel>();
            ViewBag.Categories = categories;
            ViewBag.CurrentCategory = category;
            ViewBag.SearchTerm = search;
            ViewBag.SortBy = sortBy;
            ViewBag.MinPrice = minPrice;
            ViewBag.MaxPrice = maxPrice;
            ViewBag.InStockOnly = inStockOnly;

            // Check if loading default homepage
            bool hasCustomFilters = !string.IsNullOrEmpty(sortBy) || minPrice.HasValue || maxPrice.HasValue || inStockOnly.HasValue;

            if (!category.HasValue && string.IsNullOrEmpty(search) && page == 1 && !hasCustomFilters)
            {
                var topCategories = categories.Take(5).ToList();
                var categoryTasks = new System.Collections.Generic.List<Task<ApiResponse<ProductListWithPagingViewModel>>>();
                foreach (var cat in topCategories)
                {
                    categoryTasks.Add(_apiService.GetAsync<ProductListWithPagingViewModel>($"products?category={cat.CategoryId}&pageSize=8"));
                }

                // If user is logged in, fetch their cart, wishlist, and latest order in parallel
                var token = HttpContext.Session.GetString("JWToken");
                Task<ApiResponse<CartViewModel>>? cartTask = null;
                Task<ApiResponse<System.Collections.Generic.List<WishlistResponseViewModel>>>? wishlistTask = null;
                Task<ApiResponse<System.Collections.Generic.List<OrderViewModel>>>? ordersTask = null;

                if (!string.IsNullOrEmpty(token))
                {
                    cartTask = _apiService.GetAsync<CartViewModel>("cart");
                    wishlistTask = _apiService.GetAsync<System.Collections.Generic.List<WishlistResponseViewModel>>("wishlist");
                    ordersTask = _apiService.GetAsync<System.Collections.Generic.List<OrderViewModel>>("orders/my");
                }

                var allTasks = new System.Collections.Generic.List<Task>(categoryTasks);
                if (cartTask != null) allTasks.Add(cartTask);
                if (wishlistTask != null) allTasks.Add(wishlistTask);
                if (ordersTask != null) allTasks.Add(ordersTask);

                await Task.WhenAll(allTasks);

                var categoryProducts = new System.Collections.Generic.Dictionary<int, System.Collections.Generic.List<ProductViewModel>>();
                for (int i = 0; i < topCategories.Count; i++)
                {
                    var res = categoryTasks[i].Result;
                    categoryProducts[topCategories[i].CategoryId] = res.IsSuccess && res.Data != null ? res.Data.Products : new();
                }

                ViewBag.CategoryProducts = categoryProducts;
                ViewBag.IsDefaultHome = true;

                // User quick-action stats
                int cartItemCount = 0;
                if (cartTask != null && cartTask.Result.IsSuccess && cartTask.Result.Data != null)
                {
                    cartItemCount = cartTask.Result.Data.CartItems?.Sum(i => i.Quantity) ?? 0;
                }
                ViewBag.CartItemCount = cartItemCount;

                int wishlistCount = 0;
                if (wishlistTask != null && wishlistTask.Result.IsSuccess && wishlistTask.Result.Data != null)
                {
                    wishlistCount = wishlistTask.Result.Data.Count;
                }
                ViewBag.WishlistCount = wishlistCount;

                OrderViewModel? lastOrder = null;
                if (ordersTask != null && ordersTask.Result.IsSuccess && ordersTask.Result.Data != null && ordersTask.Result.Data.Count > 0)
                {
                    lastOrder = ordersTask.Result.Data.OrderByDescending(o => o.OrderDate).FirstOrDefault();
                }
                ViewBag.LastOrder = lastOrder;

                // Return empty paging model to avoid loading root grid
                return View(new ProductListWithPagingViewModel());
            }
            else
            {
                ViewBag.IsDefaultHome = false;
                
                // Get filtered products for listing
                var url = $"products?page={page}&pageSize={pageSize}";
                if (!string.IsNullOrWhiteSpace(search)) url += $"&search={Uri.EscapeDataString(search.Trim())}";
                if (category.HasValue) url += $"&category={category.Value}";
                if (!string.IsNullOrEmpty(sortBy)) url += $"&sortBy={sortBy}";
                if (minPrice.HasValue) url += $"&minPrice={minPrice.Value}";
                if (maxPrice.HasValue) url += $"&maxPrice={maxPrice.Value}";
                if (inStockOnly.HasValue) url += $"&inStockOnly={inStockOnly.Value}";

                var productsResponse = await _apiService.GetAsync<ProductListWithPagingViewModel>(url);
                var model = productsResponse.IsSuccess ? productsResponse.Data : new ProductListWithPagingViewModel();

                return View(model);
            }
        }

        [HttpGet]
        public async Task<IActionResult> Notifications()
        {
            var token = HttpContext.Session.GetString("JWToken");
            if (string.IsNullOrEmpty(token)) return RedirectToAction("Login", "Account");

            var response = await _apiService.GetAsync<System.Collections.Generic.List<NotificationResponseViewModel>>("notifications");
            var model = response.IsSuccess ? response.Data : new();

            // Mark notifications as read in background
            if (model.Count > 0)
            {
                await _apiService.PutAsync<object, object>("notifications/read", new { });
            }

            return View(model);
        }

        public IActionResult About()
        {
            return View();
        }

        public IActionResult Contact()
        {
            return View();
        }

        public IActionResult Faq()
        {
            return View();
        }

        public IActionResult Terms()
        {
            return View();
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
