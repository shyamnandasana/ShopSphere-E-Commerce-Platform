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
    public class NotificationService
    {
        private readonly AppDbContext _context;

        public NotificationService(AppDbContext context)
        {
            _context = context;
        }

        public async Task<List<NotificationResponseDto>> GetNotificationsByUserIdAsync(string userId)
        {
            return await _context.Notifications
                .Where(n => n.UserId == userId)
                .OrderByDescending(n => n.CreatedAt)
                .Select(n => new NotificationResponseDto
                {
                    NotificationId = n.NotificationId,
                    Title = n.Title,
                    Message = n.Message,
                    Type = n.Type,
                    IsRead = n.IsRead,
                    RedirectUrl = n.RedirectUrl,
                    CreatedAt = n.CreatedAt
                }).ToListAsync();
        }

        public async Task<Notification> CreateNotificationAsync(
            string userId, string title, string message, string type, string? redirectUrl = null)
        {
            var notification = new Notification
            {
                UserId = userId,
                Title = title,
                Message = message,
                Type = type, // OrderPlaced/Shipped/PaymentFailed/Offer/Refund
                IsRead = false,
                RedirectUrl = redirectUrl,
                CreatedAt = DateTime.UtcNow
            };

            _context.Notifications.Add(notification);
            await _context.SaveChangesAsync();
            return notification;
        }

        public async Task<bool> MarkAllAsReadAsync(string userId)
        {
            var notifications = await _context.Notifications
                .Where(n => n.UserId == userId && !n.IsRead)
                .ToListAsync();

            if (notifications.Count == 0) return true;

            foreach (var n in notifications)
            {
                n.IsRead = true;
            }

            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> HasCouponOfferBeenSentAsync(Coupon coupon)
        {
            if (coupon == null || coupon.ExpiryDate < DateTime.UtcNow)
            {
                return false;
            }

            var threshold = coupon.CreatedAt.AddMinutes(-5);
            return await _context.Notifications.AnyAsync(n =>
                n.Type == "Offer" &&
                n.Title.Contains(coupon.Code) &&
                n.CreatedAt >= threshold);
        }

        public async Task<bool> HasCouponOfferBeenSentToUserAsync(string userId, Coupon coupon)
        {
            if (coupon == null || string.IsNullOrEmpty(userId) || coupon.ExpiryDate < DateTime.UtcNow)
            {
                return false;
            }

            var threshold = coupon.CreatedAt.AddMinutes(-5);
            return await _context.Notifications.AnyAsync(n =>
                n.UserId == userId &&
                n.Type == "Offer" &&
                n.Title.Contains(coupon.Code) &&
                n.CreatedAt >= threshold);
        }

        public async Task<int> BroadcastCouponNotificationAsync(Coupon coupon, string? customMessage = null)
        {
            if (await HasCouponOfferBeenSentAsync(coupon))
            {
                return 0;
            }

            var customerUserIds = await _context.Users
                .Where(u => u.Role == "Customer" && u.IsActive)
                .Select(u => u.UserId)
                .ToListAsync();

            if (customerUserIds.Count == 0) return 0;

            var title = $"🎁 Exclusive Offer: Use Coupon {coupon.Code}";
            var desc = !string.IsNullOrWhiteSpace(customMessage) 
                ? customMessage 
                : $"Enjoy savings on your order! Apply code '{coupon.Code}' at checkout to get {(coupon.DiscountType == "Percentage" ? $"{coupon.DiscountValue}% OFF" : (coupon.DiscountType == "FreeShipping" ? "Free Shipping" : $"₹{coupon.DiscountValue} OFF"))} (Min. Order: ₹{coupon.MinOrderAmount}).";

            var notifications = customerUserIds.Select(uid => new Notification
            {
                UserId = uid,
                Title = title,
                Message = desc,
                Type = "Offer",
                IsRead = false,
                RedirectUrl = "/Order/Checkout",
                CreatedAt = DateTime.UtcNow
            }).ToList();

            _context.Notifications.AddRange(notifications);
            await _context.SaveChangesAsync();
            return notifications.Count;
        }

        public async Task<Notification?> SendCouponToUserAsync(string userId, Coupon coupon, string? customMessage = null)
        {
            if (await HasCouponOfferBeenSentToUserAsync(userId, coupon))
            {
                return null;
            }

            var title = $"🎁 Exclusive Offer: Use Coupon {coupon.Code}";
            var desc = !string.IsNullOrWhiteSpace(customMessage) 
                ? customMessage 
                : $"Exclusive offer for you! Apply code '{coupon.Code}' at checkout to get {(coupon.DiscountType == "Percentage" ? $"{coupon.DiscountValue}% OFF" : (coupon.DiscountType == "FreeShipping" ? "Free Shipping" : $"₹{coupon.DiscountValue} OFF"))} (Min. Order: ₹{coupon.MinOrderAmount}).";

            var notification = new Notification
            {
                UserId = userId,
                Title = title,
                Message = desc,
                Type = "Offer",
                IsRead = false,
                RedirectUrl = "/Order/Checkout",
                CreatedAt = DateTime.UtcNow
            };

            _context.Notifications.Add(notification);
            await _context.SaveChangesAsync();
            return notification;
        }
    }
}
