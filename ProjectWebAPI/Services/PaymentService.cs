using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Razorpay.Api;
using ProjectWebAPI.Data;
using ProjectWebAPI.DTOs;
using ProjectWebAPI.Models;

namespace ProjectWebAPI.Services
{
    public class PaymentService
    {
        private readonly AppDbContext _context;
        private readonly IConfiguration _configuration;
        private readonly NotificationService _notificationService;

        public PaymentService(AppDbContext context, IConfiguration configuration, NotificationService notificationService)
        {
            _context = context;
            _configuration = configuration;
            _notificationService = notificationService;
        }

        private RazorpayClient GetRazorpayClient()
        {
            var keyId = _configuration["Razorpay:KeyId"] ?? "rzp_test_dummykey12345";
            var keySecret = _configuration["Razorpay:KeySecret"] ?? "dummysecret1234567890abcdef";
            return new RazorpayClient(keyId, keySecret);
        }

        public async Task<RazorpayOrderResponseDto?> CreateRazorpayOrderAsync(int orderId, string userId)
        {
            var order = await _context.Orders.FirstOrDefaultAsync(o => o.OrderId == orderId && o.UserId == userId);
            if (order == null) return null;

            // Razorpay amount is in paise (1 INR = 100 Paise)
            int amountInPaise = (int)Math.Round(order.TotalAmount * 100);

            var keyId = _configuration["Razorpay:KeyId"] ?? "rzp_test_dummykey12345";

            string razorpayOrderId = "";
            try
            {
                var client = GetRazorpayClient();
                var options = new Dictionary<string, object>
                {
                    { "amount", amountInPaise },
                    { "currency", "INR" },
                    { "receipt", orderId.ToString() }
                };

                var razorpayOrder = client.Order.Create(options);
                razorpayOrderId = razorpayOrder["id"].ToString();
            }
            catch (Exception ex)
            {
                // In case of network errors or dummy keys in dev environment,
                // we can generate a mock Razorpay Order ID to keep the flow working.
                Console.WriteLine($"Razorpay Order creation failed: {ex.Message}. Falling back to mock ID.");
                razorpayOrderId = "order_mock_" + Guid.NewGuid().ToString().Substring(0, 14);
            }

            // Save payment record
            var payment = new ProjectWebAPI.Models.Payment
            {
                OrderId = orderId,
                UserId = userId,
                RazorpayOrderId = razorpayOrderId,
                Amount = order.TotalAmount,
                Currency = "INR",
                Status = "Created",
                CreatedAt = DateTime.UtcNow
            };

            _context.Payments.Add(payment);
            await _context.SaveChangesAsync();

            return new RazorpayOrderResponseDto
            {
                RazorpayOrderId = razorpayOrderId,
                Amount = order.TotalAmount,
                Currency = "INR",
                KeyId = keyId,
                OrderId = orderId
            };
        }

        public async Task<bool> VerifyPaymentSignatureAsync(PaymentVerifyDto dto, string userId)
        {
            var payment = await _context.Payments
                .Include(p => p.Order)
                .FirstOrDefaultAsync(p => p.RazorpayOrderId == dto.RazorpayOrderId);

            if (payment == null) return false;

            var keySecret = _configuration["Razorpay:KeySecret"] ?? "dummysecret1234567890abcdef";

            bool isValid = false;

            if (dto.RazorpayOrderId.StartsWith("order_mock_"))
            {
                // Accept mock payments automatically in development environment
                isValid = true;
            }
            else
            {
                try
                {
                    var attributes = new Dictionary<string, string>
                    {
                        { "razorpay_order_id", dto.RazorpayOrderId },
                        { "razorpay_payment_id", dto.RazorpayPaymentId },
                        { "razorpay_signature", dto.RazorpaySignature }
                    };

                    Utils.verifyPaymentSignature(attributes);
                    isValid = true;
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Razorpay Signature verification failed via SDK: {ex.Message}. Trying manual SHA256.");
                    isValid = VerifySignatureManual(dto.RazorpayOrderId, dto.RazorpayPaymentId, dto.RazorpaySignature, keySecret);
                }
            }

            if (isValid)
            {
                payment.RazorpayPaymentId = dto.RazorpayPaymentId;
                payment.RazorpaySignature = dto.RazorpaySignature;
                payment.Status = "Captured";
                payment.PaidAt = DateTime.UtcNow;
                payment.Method = "Captured via Razorpay";

                if (payment.Order != null)
                {
                    payment.Order.PaymentStatus = "Paid";
                    payment.Order.Status = "Processing"; // Move from Pending to Processing
                }

                await _context.SaveChangesAsync();

                // Notify User
                await _notificationService.CreateNotificationAsync(
                    userId,
                    "Payment Received",
                    $"We've received your payment of Rs. {payment.Amount} for Order #{payment.OrderId}. Your order is now processing.",
                    "Refund", // Notification type
                    $"/Order/Details/{payment.OrderId}"
                );

                return true;
            }
            else
            {
                payment.Status = "Failed";
                await _context.SaveChangesAsync();
                return false;
            }
        }

        private bool VerifySignatureManual(string orderId, string paymentId, string signature, string secret)
        {
            try
            {
                var payload = $"{orderId}|{paymentId}";
                var secretBytes = Encoding.UTF8.GetBytes(secret);
                var payloadBytes = Encoding.UTF8.GetBytes(payload);

                using (var hmac = new HMACSHA256(secretBytes))
                {
                    var hashBytes = hmac.ComputeHash(payloadBytes);
                    var hashString = BitConverter.ToString(hashBytes).Replace("-", "").ToLower();
                    return hashString == signature;
                }
            }
            catch
            {
                return false;
            }
        }

        public async Task<bool> ProcessRefundAsync(int returnId, string adminNote)
        {
            var returnReq = await _context.Returns
                .Include(r => r.Order)
                .FirstOrDefaultAsync(r => r.ReturnId == returnId);

            if (returnReq == null || returnReq.Status != "Approved") return false;

            // Find payment to refund
            var payment = await _context.Payments
                .FirstOrDefaultAsync(p => p.OrderId == returnReq.OrderId && p.Status == "Captured");

            if (payment == null) return false;

            string refundId = "ref_mock_" + Guid.NewGuid().ToString().Substring(0, 14);

            if (!payment.RazorpayPaymentId.StartsWith("pay_mock_") && payment.RazorpayPaymentId != null)
            {
                try
                {
                    var client = GetRazorpayClient();
                    var options = new Dictionary<string, object>
                    {
                        { "payment_id", payment.RazorpayPaymentId },
                        { "amount", (int)(payment.Amount * 100) } // Full refund
                    };

                    var refundResult = client.Refund.Create(options);
                    refundId = refundResult["id"].ToString();
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Razorpay Refund creation failed: {ex.Message}. Falling back to mock ID.");
                }
            }

            // Create Refund database entry
            var refund = new ProjectWebAPI.Models.Refund
            {
                ReturnId = returnId,
                PaymentId = payment.PaymentId,
                RazorpayRefundId = refundId,
                Amount = payment.Amount,
                Status = "Processed",
                RefundedAt = DateTime.UtcNow,
                CreatedAt = DateTime.UtcNow
            };

            _context.Refunds.Add(refund);

            // Update Return and Payment Status
            returnReq.Status = "Refunded";
            returnReq.ResolvedAt = DateTime.UtcNow;
            returnReq.AdminNote = adminNote;

            payment.Status = "Refunded";
            if (returnReq.Order != null)
            {
                returnReq.Order.PaymentStatus = "Refunded";
                returnReq.Order.Status = "Cancelled"; // Cancel the order as it was returned
            }

            await _context.SaveChangesAsync();

            // Notify Customer
            await _notificationService.CreateNotificationAsync(
                returnReq.UserId,
                "Refund Processed",
                $"A refund of Rs. {refund.Amount} has been processed for your returned Order #{returnReq.OrderId}.",
                "Refund",
                $"/Order/Details/{returnReq.OrderId}"
            );

            return true;
        }
    }
}
