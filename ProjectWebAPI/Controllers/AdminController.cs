using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProjectWebAPI.Data;
using ProjectWebAPI.DTOs;

namespace ProjectWebAPI.Controllers
{
    [ApiController]
    [Route("api/admin")]
    [Authorize(Roles = "Admin")]
    public class AdminController : ControllerBase
    {
        private readonly AppDbContext _context;

        public AdminController(AppDbContext context)
        {
            _context = context;
        }

        [HttpGet("dashboard")]
        public async Task<IActionResult> GetDashboardStats()
        {
            var totalProducts = await _context.Products.CountAsync(p => p.IsActive);
            var totalCategories = await _context.Categories.CountAsync(c => c.IsActive);
            var totalOrders = await _context.Orders.CountAsync();
            var totalCustomers = await _context.Users.CountAsync(u => u.Role == "Customer");
            var totalRevenue = await _context.Orders
                .Where(o => o.PaymentStatus == "Paid")
                .SumAsync(o => (decimal?)o.TotalAmount) ?? 0m;
            var totalPendingReturns = await _context.Returns.CountAsync(r => r.Status == "Requested");

            var recentOrders = await _context.Orders
                .Include(o => o.User)
                .OrderByDescending(o => o.OrderDate)
                .Take(5)
                .Select(o => new OrderResponseDto
                {
                    OrderId = o.OrderId,
                    UserId = o.UserId,
                    UserFullName = o.User != null ? o.User.FullName : "Unknown",
                    UserEmail = o.User != null ? o.User.Email : string.Empty,
                    OrderDate = o.OrderDate,
                    TotalAmount = o.TotalAmount,
                    Status = o.Status,
                    ShippingAddress = o.ShippingAddress,
                    PaymentMethod = o.PaymentMethod,
                    PaymentStatus = o.PaymentStatus,
                    Notes = o.Notes
                }).ToListAsync();

            return Ok(new
            {
                totalProducts,
                totalCategories,
                totalOrders,
                totalRevenue,
                totalPendingReturns,
                totalCustomers,
                recentOrders
            });
        }
              
        [HttpGet("dashboard-charts")]
        public async Task<IActionResult> GetDashboardCharts()
        {
            var now = DateTime.UtcNow;
            var sixMonthsAgo = now.AddMonths(-5);
            var startDate = new DateTime(sixMonthsAgo.Year, sixMonthsAgo.Month, 1, 0, 0, 0, DateTimeKind.Utc);

            var orders = await _context.Orders
                .Where(o => o.OrderDate >= startDate)
                .Select(o => new { o.OrderDate, o.TotalAmount, o.Status, o.PaymentStatus })
                .ToListAsync();

            // Monthly grouping
            var monthlyList = new List<object>();
            for (int i = 5; i >= 0; i--)
            {
                var targetMonth = now.AddMonths(-i);
                var monthOrders = orders.Where(o => o.OrderDate.Year == targetMonth.Year && o.OrderDate.Month == targetMonth.Month).ToList();
                var monthRevenue = monthOrders.Where(o => o.PaymentStatus == "Paid").Sum(o => o.TotalAmount);
                var monthOrderCount = monthOrders.Count;
                monthlyList.Add(new
                {
                    month = targetMonth.ToString("MMM yyyy"),
                    revenue = monthRevenue,
                    orderCount = monthOrderCount
                });
            }

            // Category sales
            var categorySales = await _context.OrderItems
                .Include(oi => oi.Product)
                    .ThenInclude(p => p.Category)
                .Where(oi => oi.Product != null && oi.Product.Category != null)
                .GroupBy(oi => oi.Product!.Category!.Name)
                .Select(g => new
                {
                    categoryName = g.Key,
                    totalSales = g.Sum(oi => oi.Subtotal),
                    itemsSold = g.Sum(oi => oi.Quantity)
                })
                .OrderByDescending(c => c.totalSales)
                .Take(6)
                .ToListAsync();

            // Status counts
            var allStatuses = await _context.Orders
                .GroupBy(o => o.Status)
                .Select(g => new { status = g.Key, count = g.Count() })
                .ToListAsync();

            return Ok(new
            {
                monthlyTrend = monthlyList,
                categorySales,
                orderStatuses = allStatuses
            });
        }

        // --- CUSTOMER MANAGEMENT ---
        [HttpGet("customers")]
        public async Task<IActionResult> GetCustomers([FromQuery] string? search)
        {
            var query = _context.Users
                .Where(u => u.Role == "Customer")
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                var s = search.Trim().ToLower();
                query = query.Where(u => u.FullName.ToLower().Contains(s) || 
                                         u.Email.ToLower().Contains(s) || 
                                         (u.PhoneNumber != null && u.PhoneNumber.Contains(s)));
            }
                                        
            var customers = await query
                .OrderByDescending(u => u.CreatedAt)
                .Select(u => new
                {
                    u.UserId,
                    u.FullName,
                    u.Email,
                    u.PhoneNumber,
                    u.Role,
                    u.IsActive,
                    u.GoogleId,
                    u.CreatedAt,
                    TotalOrders = u.Orders.Count(),
                    TotalSpent = u.Orders.Where(o => o.PaymentStatus == "Paid").Sum(o => (decimal?)o.TotalAmount) ?? 0m,
                    AddressCount = u.Addresses.Count()
                })
                .ToListAsync();

            return Ok(customers);
        }

        [HttpGet("customers/{userId}")]
        public async Task<IActionResult> GetCustomerDetails(string userId)
        {
            var user = await _context.Users
                .Include(u => u.Addresses)
                .Include(u => u.Orders)
                .FirstOrDefaultAsync(u => u.UserId == userId);

            if (user == null) return NotFound(new { message = "Customer not found." });

            var customerDto = new
            {
                user.UserId,
                user.FullName,
                user.Email,
                user.PhoneNumber,
                user.Role,
                user.IsActive,
                user.GoogleId,
                user.CreatedAt,
                TotalOrders = user.Orders.Count,
                TotalSpent = user.Orders.Where(o => o.PaymentStatus == "Paid").Sum(o => o.TotalAmount),
                AddressCount = user.Addresses.Count
            };

            var orders = user.Orders
                .OrderByDescending(o => o.OrderDate)
                .Select(o => new OrderResponseDto
                {
                    OrderId = o.OrderId,
                    UserId = o.UserId,
                    UserFullName = user.FullName,
                    UserEmail = user.Email,
                    OrderDate = o.OrderDate,
                    TotalAmount = o.TotalAmount,
                    Status = o.Status,
                    ShippingAddress = o.ShippingAddress,
                    PaymentMethod = o.PaymentMethod,
                    PaymentStatus = o.PaymentStatus
                })
                .ToList();

            var addresses = user.Addresses
                .OrderByDescending(a => a.IsDefault)
                .Select(a => new
                {
                    a.AddressId,
                    a.UserId,
                    a.FullName,
                    a.PhoneNumber,
                    FullAddress = string.IsNullOrEmpty(a.FullAddress) ? a.AddressLine1 : a.FullAddress,
                    a.Landmark,
                    a.Latitude,
                    a.Longitude,
                    a.City,
                    a.State,
                    PostalCode = string.IsNullOrEmpty(a.PostalCode) ? a.PinCode : a.PostalCode,
                    a.IsDefault,
                    a.CreatedAt
                })
                .ToList();

            return Ok(new
            {
                Customer = customerDto,
                Orders = orders,
                Addresses = addresses
            });
        }

        [HttpPut("customers/{userId}/toggle-status")]
        public async Task<IActionResult> ToggleCustomerStatus(string userId)
        {
            var user = await _context.Users.FirstOrDefaultAsync(u => u.UserId == userId);
            if (user == null) return NotFound(new { message = "Customer not found." });

            user.IsActive = !user.IsActive;
            await _context.SaveChangesAsync();

            return Ok(new 
            { 
                message = $"Customer account {(user.IsActive ? "activated" : "deactivated")} successfully.", 
                isActive = user.IsActive 
            });
        }

        // --- REVIEW MANAGEMENT ---
        [HttpGet("reviews")]
        public async Task<IActionResult> GetReviews([FromQuery] string? search, [FromQuery] int? rating, [FromQuery] int? productId)
        {
            var query = _context.Reviews
                .Include(r => r.Product)
                    .ThenInclude(p => p!.Category)
                .Include(r => r.Product)
                    .ThenInclude(p => p!.ProductImages)
                .Include(r => r.User)
                .AsQueryable();

            if (productId.HasValue && productId.Value > 0)
            {
                query = query.Where(r => r.ProductId == productId.Value);
            }

            if (rating.HasValue && rating.Value >= 1 && rating.Value <= 5)
            {
                query = query.Where(r => r.Rating == rating.Value);
            }

            if (!string.IsNullOrWhiteSpace(search))
            {
                var s = search.Trim().ToLower();
                query = query.Where(r => 
                    (r.Comment != null && r.Comment.ToLower().Contains(s)) ||
                    (r.Product != null && r.Product.Name.ToLower().Contains(s)) ||
                    (r.User != null && (r.User.FullName.ToLower().Contains(s) || r.User.Email.ToLower().Contains(s)))
                );
            }

            var reviews = await query
                .OrderByDescending(r => r.CreatedAt)
                .Select(r => new AdminReviewDto
                {
                    ReviewId = r.ReviewId,
                    ProductId = r.ProductId,
                    ProductName = r.Product != null ? r.Product.Name : "Unknown Product",
                    ProductImageUrl = r.Product != null ? (r.Product.ImageUrl ?? (r.Product.ProductImages.FirstOrDefault() != null ? r.Product.ProductImages.FirstOrDefault()!.ImageUrl : null)) : null,
                    CategoryName = r.Product != null && r.Product.Category != null ? r.Product.Category.Name : "General",
                    UserId = r.UserId,
                    UserFullName = r.User != null ? r.User.FullName : "Customer",
                    UserEmail = r.User != null ? r.User.Email : string.Empty,
                    Rating = r.Rating,
                    Comment = r.Comment,
                    CreatedAt = r.CreatedAt
                })
                .ToListAsync();

            return Ok(reviews);
        }

        [HttpDelete("reviews/{reviewId}")]
        public async Task<IActionResult> DeleteReview(int reviewId)
        {
            var review = await _context.Reviews.FindAsync(reviewId);
            if (review == null)
            {
                return NotFound(new { message = "Review not found." });
            }

            int productId = review.ProductId;
            _context.Reviews.Remove(review);
            await _context.SaveChangesAsync();

            // Recompute average rating for the product
            var product = await _context.Products.FindAsync(productId);
            if (product != null)
            {
                var remainingReviews = await _context.Reviews.Where(r => r.ProductId == productId).ToListAsync();
                product.Rating = remainingReviews.Count > 0 ? (decimal)remainingReviews.Average(r => r.Rating) : 0.00m;
                await _context.SaveChangesAsync();
            }

            return Ok(new { message = "Review deleted successfully and product rating updated." });
        }
    }
}
