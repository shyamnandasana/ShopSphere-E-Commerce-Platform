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
    public class ReturnService
    {
        private readonly AppDbContext _context;
        private readonly NotificationService _notificationService;

        public ReturnService(AppDbContext context, NotificationService notificationService)
        {
            _context = context;
            _notificationService = notificationService;
        }

        public async Task<ReturnResponseDto?> SubmitReturnRequestAsync(string userId, ReturnCreateDto dto)
        {
            // Verify order exists, belongs to user, is Delivered, and has no active return request
            var order = await _context.Orders
                .FirstOrDefaultAsync(o => o.OrderId == dto.OrderId && o.UserId == userId);

            if (order == null)
            {
                throw new InvalidOperationException("Order not found.");
            }

            if (!order.Status.Equals("Delivered", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("You can only return items from a delivered order.");
            }

            var existingReturn = await _context.Returns
                .AnyAsync(r => r.OrderId == dto.OrderId);

            if (existingReturn)
            {
                throw new InvalidOperationException("A return request has already been submitted for this order.");
            }

            var returnRequest = new Return
            {
                OrderId = dto.OrderId,
                UserId = userId,
                Reason = dto.Reason,
                Status = "Requested",
                ReturnType = dto.ReturnType, // Refund / Replacement
                RequestedAt = DateTime.UtcNow
            };

            _context.Returns.Add(returnRequest);
            await _context.SaveChangesAsync();

            // Notify Admin (optional in-app alert, or log notification to user confirming request)
            await _notificationService.CreateNotificationAsync(
                userId,
                "Return Request Submitted",
                $"Your return request for Order #{dto.OrderId} has been submitted for review.",
                "Refund",
                $"/Order/Details/{dto.OrderId}"
            );

            return await GetReturnByIdAsync(returnRequest.ReturnId);
        }

        public async Task<ReturnResponseDto?> GetReturnByIdAsync(int returnId)
        {
            var r = await _context.Returns
                .Include(r => r.Order)
                .Include(r => r.User)
                .Include(r => r.Refund)
                .FirstOrDefaultAsync(r => r.ReturnId == returnId);

            if (r == null) return null;

            return new ReturnResponseDto
            {
                ReturnId = r.ReturnId,
                OrderId = r.OrderId,
                UserId = r.UserId,
                UserFullName = r.User?.FullName ?? "Unknown User",
                Reason = r.Reason,
                Status = r.Status,
                ReturnType = r.ReturnType,
                RequestedAt = r.RequestedAt,
                ResolvedAt = r.ResolvedAt,
                AdminNote = r.AdminNote,
                RefundAmount = r.Refund?.Amount,
                RefundStatus = r.Refund?.Status
            };
        }

        public async Task<List<ReturnResponseDto>> GetMyReturnsAsync(string userId)
        {
            return await _context.Returns
                .Include(r => r.User)
                .Include(r => r.Refund)
                .Where(r => r.UserId == userId)
                .OrderByDescending(r => r.RequestedAt)
                .Select(r => new ReturnResponseDto
                {
                    ReturnId = r.ReturnId,
                    OrderId = r.OrderId,
                    UserId = r.UserId,
                    UserFullName = r.User != null ? r.User.FullName : "Unknown User",
                    Reason = r.Reason,
                    Status = r.Status,
                    ReturnType = r.ReturnType,
                    RequestedAt = r.RequestedAt,
                    ResolvedAt = r.ResolvedAt,
                    AdminNote = r.AdminNote,
                    RefundAmount = r.Refund != null ? r.Refund.Amount : null,
                    RefundStatus = r.Refund != null ? r.Refund.Status : null
                }).ToListAsync();
        }

        public async Task<List<ReturnResponseDto>> GetAllReturnsAsync()
        {
            return await _context.Returns
                .Include(r => r.User)
                .Include(r => r.Refund)
                .OrderByDescending(r => r.RequestedAt)
                .Select(r => new ReturnResponseDto
                {
                    ReturnId = r.ReturnId,
                    OrderId = r.OrderId,
                    UserId = r.UserId,
                    UserFullName = r.User != null ? r.User.FullName : "Unknown User",
                    Reason = r.Reason,
                    Status = r.Status,
                    ReturnType = r.ReturnType,
                    RequestedAt = r.RequestedAt,
                    ResolvedAt = r.ResolvedAt,
                    AdminNote = r.AdminNote,
                    RefundAmount = r.Refund != null ? r.Refund.Amount : null,
                    RefundStatus = r.Refund != null ? r.Refund.Status : null
                }).ToListAsync();
        }

        public async Task<bool> UpdateReturnStatusAsync(int returnId, string status, string? adminNote)
        {
            var returnReq = await _context.Returns.FindAsync(returnId);
            if (returnReq == null) return false;

            returnReq.Status = status;
            returnReq.AdminNote = adminNote;
            
            if (status == "Approved" || status == "Rejected" || status == "Refunded")
            {
                returnReq.ResolvedAt = DateTime.UtcNow;
            }

            await _context.SaveChangesAsync();

            // Notify User
            await _notificationService.CreateNotificationAsync(
                returnReq.UserId,
                $"Return Request Update",
                $"Your return request for Order #{returnReq.OrderId} has been updated to: {status}.",
                "Refund",
                $"/Order/Details/{returnReq.OrderId}"
            );

            return true;
        }
    }
}
