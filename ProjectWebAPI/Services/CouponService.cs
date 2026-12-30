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
    public class CouponService
    {
        private readonly AppDbContext _context;

        public CouponService(AppDbContext context)
        {
            _context = context;
        }

        public async Task<CouponValidateResponseDto> ValidateCouponAsync(string code, decimal cartTotal, string userId)
        {
            var coupon = await _context.Coupons
                .FirstOrDefaultAsync(c => c.Code == code && c.IsActive);

            if (coupon == null)
            {
                return new CouponValidateResponseDto { IsValid = false, Code = code, DiscountAmount = 0, Message = "Invalid coupon code." };
            }

            if (coupon.ExpiryDate < DateTime.UtcNow)
            {
                return new CouponValidateResponseDto { IsValid = false, Code = code, DiscountAmount = 0, Message = "Coupon has expired." };
            }

            if (cartTotal < coupon.MinOrderAmount)
            {
                return new CouponValidateResponseDto { IsValid = false, Code = code, DiscountAmount = 0, Message = $"Minimum order amount of Rs. {coupon.MinOrderAmount} required." };
            }

            if (coupon.UsedCount >= coupon.UsageLimit)
            {
                return new CouponValidateResponseDto { IsValid = false, Code = code, DiscountAmount = 0, Message = "Coupon usage limit reached." };
            }

            // Check if user has already used this coupon
            var hasUsed = await _context.CouponUsages
                .AnyAsync(cu => cu.CouponId == coupon.CouponId && cu.UserId == userId);

            if (hasUsed)
            {
                return new CouponValidateResponseDto { IsValid = false, Code = code, DiscountAmount = 0, Message = "You have already used this coupon." };
            }

            decimal discount = 0;
            if (coupon.DiscountType.Equals("Percentage", StringComparison.OrdinalIgnoreCase))
            {
                discount = cartTotal * (coupon.DiscountValue / 100);
                if (coupon.MaxDiscount.HasValue && discount > coupon.MaxDiscount.Value)
                {
                    discount = coupon.MaxDiscount.Value;
                }
            }
            else if (coupon.DiscountType.Equals("FreeShipping", StringComparison.OrdinalIgnoreCase))
            {
                discount = coupon.DiscountValue > 0 ? coupon.DiscountValue : 50m; // Default standard shipping fee waiver
                if (discount > cartTotal) discount = cartTotal;
            }
            else // FixedAmount / Fixed
            {
                discount = coupon.DiscountValue;
                if (discount > cartTotal)
                {
                    discount = cartTotal;
                }
            }

            return new CouponValidateResponseDto
            {
                IsValid = true,
                Code = coupon.Code,
                DiscountAmount = Math.Round(discount, 2),
                Message = "Coupon applied successfully!"
            };
        }

        public async Task<List<Coupon>> GetCouponsAsync()
        {
            var coupons = await _context.Coupons.OrderByDescending(c => c.CouponId).ToListAsync();

            var now = DateTime.UtcNow;
            var activeCoupons = coupons.Where(c => c.IsActive && c.ExpiryDate >= now).ToList();
            if (activeCoupons.Count > 0)
            {
                var offerTitles = await _context.Notifications
                    .Where(n => n.Type == "Offer")
                    .Select(n => n.Title)
                    .Distinct()
                    .ToListAsync();

                foreach (var c in activeCoupons)
                {
                    if (offerTitles.Any(t => t != null && t.Contains(c.Code, StringComparison.OrdinalIgnoreCase)))
                    {
                        c.IsOfferSent = true;
                    }
                }
            }

            return coupons;
        }

        public async Task<Coupon> CreateCouponAsync(CouponCreateDto dto)
        {
            var coupon = new Coupon
            {
                Code = dto.Code.ToUpper(),
                Description = dto.Description,
                DiscountType = dto.DiscountType,
                DiscountValue = dto.DiscountValue,
                MinOrderAmount = dto.MinOrderAmount,
                MaxDiscount = dto.MaxDiscount,
                UsageLimit = dto.UsageLimit,
                UsedCount = 0,
                IsActive = dto.IsActive,
                ExpiryDate = dto.ExpiryDate,
                CreatedAt = DateTime.UtcNow
            };

            _context.Coupons.Add(coupon);
            await _context.SaveChangesAsync();
            return coupon;
        }

        public async Task<List<Coupon>> GetAvailableCouponsForCustomerAsync(string? userId)
        {
            if (string.IsNullOrEmpty(userId))
            {
                return new List<Coupon>();
            }

            var now = DateTime.UtcNow;

            // 1. Get coupons already used by this specific user
            var usedCouponIds = await _context.CouponUsages
                .Where(cu => cu.UserId == userId)
                .Select(cu => cu.CouponId)
                .ToListAsync();

            // 2. Find only the coupon codes sent specifically to this user in their notifications
            var userNotificationTexts = await _context.Notifications
                .Where(n => n.UserId == userId && n.Type == "Offer")
                .Select(n => (n.Title + " " + n.Message).ToUpper())
                .ToListAsync();

            if (userNotificationTexts.Count == 0)
            {
                return new List<Coupon>();
            }

            // 3. Find active valid coupons matching this user's notifications
            var activeCoupons = await _context.Coupons
                .Where(c => c.IsActive && c.ExpiryDate >= now && c.UsedCount < c.UsageLimit)
                .ToListAsync();

            return activeCoupons
                .Where(c => !usedCouponIds.Contains(c.CouponId) &&
                            userNotificationTexts.Any(t => t.Contains(c.Code.ToUpper())))
                .OrderByDescending(c => c.DiscountValue)
                .ToList();
        }

        public async Task<Coupon?> GetCouponByIdAsync(int id)
        {
            return await _context.Coupons.FindAsync(id);
        }

        public async Task<Coupon?> UpdateCouponAsync(int id, CouponUpdateDto dto)
        {
            var coupon = await _context.Coupons.FindAsync(id);
            if (coupon == null) return null;

            coupon.Code = dto.Code.Trim().ToUpper();
            coupon.Description = dto.Description;
            coupon.DiscountType = dto.DiscountType;
            coupon.DiscountValue = dto.DiscountValue;
            coupon.MinOrderAmount = dto.MinOrderAmount;
            coupon.MaxDiscount = dto.MaxDiscount;
            coupon.UsageLimit = dto.UsageLimit;
            coupon.ExpiryDate = dto.ExpiryDate;
            coupon.IsActive = dto.IsActive;

            await _context.SaveChangesAsync();
            return coupon;
        }

        public async Task<bool> DeleteCouponAsync(int id)
        {
            var coupon = await _context.Coupons.FindAsync(id);
            if (coupon == null) return false;

            coupon.IsActive = false; // Soft deactivation
            await _context.SaveChangesAsync();
            return true;
        }
    }
}
