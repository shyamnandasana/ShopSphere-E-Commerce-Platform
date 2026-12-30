using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using ProjectWebAPI.Data;
using ProjectWebAPI.DTOs;
using ProjectWebAPI.Models;

namespace ProjectWebAPI.Services
{
    public class ProductService
    {
        private readonly AppDbContext _context;

        public ProductService(AppDbContext context)
        {
            _context = context;
        }

        public async Task<(List<ProductResponseDto> Products, int TotalCount)> GetProductsAsync(
            string? search, int? categoryId, int page, int pageSize,
            string? sortBy = null, decimal? minPrice = null, decimal? maxPrice = null, bool? inStockOnly = null)
        {
            var query = _context.Products
                .AsNoTracking()
                .Include(p => p.Category)
                .Include(p => p.ProductImages)
                .Where(p => p.IsActive)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                var s = search.Trim();
                query = query.Where(p => EF.Functions.Like(p.Name, $"%{s}%") || 
                                         (p.Brand != null && EF.Functions.Like(p.Brand, $"%{s}%")) || 
                                         (p.Description != null && EF.Functions.Like(p.Description, $"%{s}%")) ||
                                         (p.Category != null && EF.Functions.Like(p.Category.Name, $"%{s}%")));
            }

            if (categoryId.HasValue)
            {
                query = query.Where(p => p.CategoryId == categoryId.Value);
            }

            if (minPrice.HasValue)
            {
                query = query.Where(p => (p.DiscountPrice ?? p.Price) >= minPrice.Value);
            }

            if (maxPrice.HasValue)
            {
                query = query.Where(p => (p.DiscountPrice ?? p.Price) <= maxPrice.Value);
            }

            if (inStockOnly == true)
            {
                query = query.Where(p => p.Stock > 0);
            }

            int totalCount = await query.CountAsync();

            // Sorting logic
            switch (sortBy?.ToLower())
            {
                case "price_asc":
                    query = query.OrderBy(p => p.DiscountPrice ?? p.Price);
                    break;
                case "price_desc":
                    query = query.OrderByDescending(p => p.DiscountPrice ?? p.Price);
                    break;
                case "rating":
                    query = query.OrderByDescending(p => p.Rating);
                    break;
                case "name":
                    query = query.OrderBy(p => p.Name);
                    break;
                default:
                    query = query.OrderByDescending(p => p.ProductId);
                    break;
            }

            var productsList = await query
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(p => new ProductResponseDto
                {
                    ProductId = p.ProductId,
                    CategoryId = p.CategoryId,
                    CategoryName = p.Category != null ? p.Category.Name : string.Empty,
                    Name = p.Name,
                    Description = p.Description,
                    Price = p.Price,
                    DiscountPrice = p.DiscountPrice,
                    Stock = p.Stock,
                    ImageUrl = p.ImageUrl ?? p.ProductImages.Where(pi => pi.IsMain).Select(pi => pi.ImageUrl).FirstOrDefault(),
                    Brand = p.Brand,
                    Rating = p.Rating,
                    IsActive = p.IsActive,
                    CreatedAt = p.CreatedAt,
                    UpdatedAt = p.UpdatedAt,
                    ProductImages = p.ProductImages.Select(pi => new ProductImageDto
                    {
                        ImageId = pi.ImageId,
                        ImageUrl = pi.ImageUrl,
                        AltText = pi.AltText,
                        IsMain = pi.IsMain,
                        SortOrder = pi.SortOrder
                    }).OrderBy(pi => pi.SortOrder).ToList()
                }).ToListAsync();

            return (productsList, totalCount);
        }

        public async Task<ProductResponseDto?> GetProductByIdAsync(int id)
        {
            var p = await _context.Products
                .Include(p => p.Category)
                .Include(p => p.ProductImages)
                .Include(p => p.Reviews)
                    .ThenInclude(r => r.User)
                .FirstOrDefaultAsync(p => p.ProductId == id && p.IsActive);

            if (p == null) return null;

            var deliveredBuyerUserIds = await _context.Orders
                .Where(o => o.Status == "Delivered" && o.OrderItems.Any(oi => oi.ProductId == id))
                .Select(o => o.UserId)
                .Distinct()
                .ToListAsync();

            return new ProductResponseDto
            {
                ProductId = p.ProductId,
                CategoryId = p.CategoryId,
                CategoryName = p.Category != null ? p.Category.Name : string.Empty,
                Name = p.Name,  
                Description = p.Description,
                Price = p.Price,
                DiscountPrice = p.DiscountPrice,
                Stock = p.Stock,
                ImageUrl = p.ImageUrl ?? p.ProductImages.Where(pi => pi.IsMain).Select(pi => pi.ImageUrl).FirstOrDefault(),
                Brand = p.Brand,
                Rating = p.Rating,
                IsActive = p.IsActive,
                CreatedAt = p.CreatedAt,
                UpdatedAt = p.UpdatedAt,
                ProductImages = p.ProductImages.Select(pi => new ProductImageDto
                {
                    ImageId = pi.ImageId,
                    ImageUrl = pi.ImageUrl,
                    AltText = pi.AltText,
                    IsMain = pi.IsMain,
                    SortOrder = pi.SortOrder
                }).OrderBy(pi => pi.SortOrder).ToList(),
                Reviews = p.Reviews.Select(r => new ReviewResponseDto
                {
                    ReviewId = r.ReviewId,
                    UserId = r.UserId,
                    UserFullName = r.User != null ? r.User.FullName : "Anonymous",
                    Rating = r.Rating,
                    Comment = r.Comment,
                    CreatedAt = r.CreatedAt,
                    IsVerifiedBuyer = deliveredBuyerUserIds.Contains(r.UserId)
                }).OrderByDescending(r => r.CreatedAt).ToList()
            };
        }

        public async Task<ProductResponseDto> CreateProductAsync(ProductCreateDto dto)
        {
            var product = new Product
            {
                CategoryId = dto.CategoryId,
                Name = dto.Name,
                Description = dto.Description,
                Price = dto.Price,
                DiscountPrice = dto.DiscountPrice,
                Stock = dto.Stock,
                ImageUrl = dto.ImageUrl,
                Brand = dto.Brand,
                IsActive = dto.IsActive,
                CreatedAt = DateTime.UtcNow
            };

            _context.Products.Add(product);
            await _context.SaveChangesAsync();

            // Default product image entry
            if (!string.IsNullOrEmpty(dto.ImageUrl))
            {
                var pImage = new ProductImage
                {
                    ProductId = product.ProductId,
                    ImageUrl = dto.ImageUrl,
                    AltText = dto.Name,
                    IsMain = true,
                    SortOrder = 1,
                    CreatedAt = DateTime.UtcNow
                };
                _context.ProductImages.Add(pImage);
                await _context.SaveChangesAsync();
            }

            return (await GetProductByIdAsync(product.ProductId))!;
        }

        public async Task<ProductResponseDto?> UpdateProductAsync(int id, ProductCreateDto dto)
        {
            var product = await _context.Products
                .Include(p => p.ProductImages)
                .FirstOrDefaultAsync(p => p.ProductId == id);
            if (product == null || !product.IsActive) return null;

            var oldImageUrl = product.ImageUrl;
            product.CategoryId = dto.CategoryId;
            product.Name = dto.Name;
            product.Description = dto.Description;
            product.Price = dto.Price;
            product.DiscountPrice = dto.DiscountPrice;
            product.Stock = dto.Stock;
            product.ImageUrl = dto.ImageUrl;
            product.Brand = dto.Brand;
            product.IsActive = dto.IsActive;
            product.UpdatedAt = DateTime.UtcNow;

            // Synchronize main image in ProductImages
            if (!string.IsNullOrEmpty(dto.ImageUrl))
            {
                var mainImg = product.ProductImages.FirstOrDefault(pi => pi.IsMain)
                              ?? product.ProductImages.FirstOrDefault(pi => pi.ImageUrl == oldImageUrl)
                              ?? product.ProductImages.FirstOrDefault();

                if (mainImg != null)
                {
                    mainImg.ImageUrl = dto.ImageUrl;
                    mainImg.AltText = $"{dto.Name} Main Image";
                    mainImg.IsMain = true;
                }
                else
                {
                    product.ProductImages.Add(new ProductImage
                    {
                        ProductId = product.ProductId,
                        ImageUrl = dto.ImageUrl,
                        AltText = $"{dto.Name} Main Image",
                        IsMain = true,
                        SortOrder = 1,
                        CreatedAt = DateTime.UtcNow
                    });
                }
            }

            await _context.SaveChangesAsync();

            return await GetProductByIdAsync(id);
        }

        public async Task<bool> DeleteProductAsync(int id)
        {
            var product = await _context.Products.FindAsync(id);
            if (product == null) return false;

            // Soft delete
            product.IsActive = false;
            product.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<ReviewResponseDto?> AddReviewAsync(int productId, string userId, ReviewCreateDto dto)
        {
            var product = await _context.Products.FindAsync(productId);
            if (product == null || !product.IsActive) return null;

            var user = await _context.Users.FindAsync(userId);
            if (user == null) return null;

            var review = new Review
            {
                ProductId = productId,
                UserId = userId,
                Rating = dto.Rating,
                Comment = dto.Comment,
                CreatedAt = DateTime.UtcNow
            };

            _context.Reviews.Add(review);
            await _context.SaveChangesAsync();

            // Recompute average rating for product
            var reviews = await _context.Reviews.Where(r => r.ProductId == productId).ToListAsync();
            product.Rating = reviews.Count > 0 ? (decimal)reviews.Average(r => r.Rating) : 0.00m;
            await _context.SaveChangesAsync();

            return new ReviewResponseDto
            {
                ReviewId = review.ReviewId,
                UserId = userId,
                UserFullName = user.FullName,
                Rating = review.Rating,
                Comment = review.Comment,
                CreatedAt = review.CreatedAt
            };
        }

        public async Task<List<CategoryDto>> GetCategoriesAsync()
        {
            return await _context.Categories
                .AsNoTracking()
                .Where(c => c.IsActive)
                .Select(c => new CategoryDto
                {
                    CategoryId = c.CategoryId,
                    Name = c.Name,
                    Description = c.Description,
                    ImageUrl = c.ImageUrl,
                    IsActive = c.IsActive,
                    CreatedAt = c.CreatedAt,
                    ProductCount = c.Products.Count(p => p.IsActive)
                }).ToListAsync();
        }

        public async Task<CategoryDto> CreateCategoryAsync(CategoryDto dto)
        {
            var category = new Category
            {
                Name = dto.Name,
                Description = dto.Description,
                ImageUrl = dto.ImageUrl,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            _context.Categories.Add(category);
            await _context.SaveChangesAsync();

            dto.CategoryId = category.CategoryId;
            dto.CreatedAt = category.CreatedAt;
            dto.IsActive = category.IsActive;

            return dto;
        }

        public async Task<CategoryDto?> GetCategoryByIdAsync(int id)
        {
            var c = await _context.Categories
                .Include(c => c.Products)
                .FirstOrDefaultAsync(c => c.CategoryId == id && c.IsActive);
            if (c == null) return null;

            return new CategoryDto
            {
                CategoryId = c.CategoryId,
                Name = c.Name,
                Description = c.Description,
                ImageUrl = c.ImageUrl,
                IsActive = c.IsActive,
                CreatedAt = c.CreatedAt,
                ProductCount = c.Products.Count(p => p.IsActive)
            };
        }

        public async Task<CategoryDto?> UpdateCategoryAsync(int id, CategoryDto dto)
        {
            var category = await _context.Categories.FindAsync(id);
            if (category == null || !category.IsActive) return null;

            category.Name = dto.Name;
            category.Description = dto.Description;
            category.ImageUrl = dto.ImageUrl;
            category.IsActive = dto.IsActive;

            await _context.SaveChangesAsync();

            dto.CategoryId = category.CategoryId;
            dto.CreatedAt = category.CreatedAt;
            return dto;
        }

        public async Task<bool> DeleteCategoryAsync(int id)
        {
            var category = await _context.Categories.FindAsync(id);
            if (category == null) return false;

            // Soft delete category
            category.IsActive = false;
            await _context.SaveChangesAsync();
            return true;
        }
    }
}
