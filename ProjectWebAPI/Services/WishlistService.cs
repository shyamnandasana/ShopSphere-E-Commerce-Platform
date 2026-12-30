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
    public class WishlistService
    {
        private readonly AppDbContext _context;

        public WishlistService(AppDbContext context)
        {
            _context = context;
        }

        public async Task<List<WishlistResponseDto>> GetWishlistByUserIdAsync(string userId)
        {
            return await _context.Wishlists
                .Include(w => w.Product)
                .Where(w => w.UserId == userId)
                .Select(w => new WishlistResponseDto
                {
                    WishlistId = w.WishlistId,
                    ProductId = w.ProductId,
                    ProductName = w.Product != null ? w.Product.Name : "Unknown Product",
                    ProductImageUrl = w.Product != null ? w.Product.ImageUrl : null,
                    Price = w.Product != null ? w.Product.Price : 0,
                    DiscountPrice = w.Product != null ? w.Product.DiscountPrice : null,
                    Brand = w.Product != null ? w.Product.Brand : null
                }).ToListAsync();
        }

        public async Task<bool> AddToWishlistAsync(string userId, int productId)
        {
            var productExists = await _context.Products.AnyAsync(p => p.ProductId == productId && p.IsActive);
            if (!productExists) return false;

            var existsInWishlist = await _context.Wishlists
                .AnyAsync(w => w.UserId == userId && w.ProductId == productId);

            if (existsInWishlist) return true; // Already wishlisted

            var wishlist = new Wishlist
            {
                UserId = userId,
                ProductId = productId,
                AddedAt = DateTime.UtcNow
            };

            _context.Wishlists.Add(wishlist);
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> RemoveFromWishlistAsync(string userId, int productId)
        {
            var wishlist = await _context.Wishlists
                .FirstOrDefaultAsync(w => w.UserId == userId && w.ProductId == productId);

            if (wishlist == null) return false;

            _context.Wishlists.Remove(wishlist);
            await _context.SaveChangesAsync();
            return true;
        }
    }
}
