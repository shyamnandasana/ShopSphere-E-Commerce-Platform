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
    public class CartService
    {
        private readonly AppDbContext _context;

        public CartService(AppDbContext context)
        {
            _context = context;
        }

            public async Task<CartResponseDto> GetCartByUserIdAsync(string userId)
            {
                var cart = await _context.Carts
                    .Include(c => c.CartItems)
                        .ThenInclude(ci => ci.Product)
                    .FirstOrDefaultAsync(c => c.UserId == userId);

                if (cart == null)
                {
                    // Create a cart if it doesn't exist (safety mechanism)
                    cart = new Cart
                    {
                        UserId = userId,
                        CreatedAt = DateTime.UtcNow
                    };
                    _context.Carts.Add(cart);
                    await _context.SaveChangesAsync();
                }

                var response = new CartResponseDto
                {
                    CartId = cart.CartId,
                    UserId = cart.UserId,
                    CartItems = cart.CartItems.Select(ci => new CartItemResponseDto
                    {
                        CartItemId = ci.CartItemId,
                        ProductId = ci.ProductId,
                        ProductName = ci.Product != null ? ci.Product.Name : "Unknown Product",
                        ProductImageUrl = ci.Product != null ? ci.Product.ImageUrl : null,
                        Quantity = ci.Quantity,
                        UnitPrice = ci.UnitPrice,
                        DiscountPrice = ci.Product != null ? ci.Product.DiscountPrice : null
                    }).ToList()
                };

                response.TotalAmount = response.CartItems.Sum(ci => ci.Subtotal);

                return response;
            }

            public async Task<CartResponseDto?> AddToCartAsync(string userId, AddToCartDto dto)
            {
                var cart = await _context.Carts
                    .Include(c => c.CartItems)
                    .FirstOrDefaultAsync(c => c.UserId == userId);

                if (cart == null)
                {
                    cart = new Cart
                    {
                        UserId = userId,
                        CreatedAt = DateTime.UtcNow
                    };
                    _context.Carts.Add(cart);
                    await _context.SaveChangesAsync();
                }

                var product = await _context.Products.FindAsync(dto.ProductId);
                if (product == null || !product.IsActive) return null;

                var existingItem = cart.CartItems.FirstOrDefault(ci => ci.ProductId == dto.ProductId);

                if (existingItem != null)
                {
                    existingItem.Quantity += dto.Quantity;
                    existingItem.UnitPrice = product.Price; // Sync price
                }
                else
                {
                    var cartItem = new CartItem
                    {
                        CartId = cart.CartId,
                        ProductId = dto.ProductId,
                        Quantity = dto.Quantity,
                        UnitPrice = product.Price
                    };
                    _context.CartItems.Add(cartItem);
                }

                cart.UpdatedAt = DateTime.UtcNow;
                await _context.SaveChangesAsync();

                return await GetCartByUserIdAsync(userId);
            }

            public async Task<CartResponseDto?> UpdateCartItemQuantityAsync(string userId, int itemId, int quantity)
            {
                var cart = await _context.Carts
                    .Include(c => c.CartItems)
                    .FirstOrDefaultAsync(c => c.UserId == userId);

                if (cart == null) return null;

                var cartItem = cart.CartItems.FirstOrDefault(ci => ci.CartItemId == itemId);
                if (cartItem == null) return null;

                var product = await _context.Products.FindAsync(cartItem.ProductId);
                if (product == null) return null;

                if (quantity <= 0)
                {
                    _context.CartItems.Remove(cartItem);
                }
                else
                {
                    cartItem.Quantity = quantity;
                    cartItem.UnitPrice = product.Price; // Sync price
                }

                cart.UpdatedAt = DateTime.UtcNow;
                await _context.SaveChangesAsync();

                return await GetCartByUserIdAsync(userId);
            }

            public async Task<CartResponseDto?> RemoveCartItemAsync(string userId, int itemId)
            {
                var cart = await _context.Carts
                    .Include(c => c.CartItems)
                    .FirstOrDefaultAsync(c => c.UserId == userId);

                if (cart == null) return null;

                var cartItem = cart.CartItems.FirstOrDefault(ci => ci.CartItemId == itemId);
                if (cartItem == null) return null;

                _context.CartItems.Remove(cartItem);
                cart.UpdatedAt = DateTime.UtcNow;
                await _context.SaveChangesAsync();

                return await GetCartByUserIdAsync(userId);
            }

            public async Task<bool> ClearCartAsync(string userId)
            {
                var cart = await _context.Carts
                    .Include(c => c.CartItems)
                    .FirstOrDefaultAsync(c => c.UserId == userId);

                if (cart == null) return false;

                _context.CartItems.RemoveRange(cart.CartItems);
                cart.UpdatedAt = DateTime.UtcNow;
                await _context.SaveChangesAsync();

                return true;
            }
        }
    }
