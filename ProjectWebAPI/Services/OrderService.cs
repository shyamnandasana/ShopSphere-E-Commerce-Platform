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
    public class OrderService
    {
        private readonly AppDbContext _context;
        private readonly CouponService _couponService;
        private readonly NotificationService _notificationService;
        private readonly IEmailService _emailService;

        public OrderService(AppDbContext context, CouponService couponService, NotificationService notificationService, IEmailService emailService)
        {
            _context = context;
            _couponService = couponService;
            _notificationService = notificationService;
            _emailService = emailService;
        }

        public async Task<OrderResponseDto?> PlaceOrderAsync(string userId, OrderCreateDto dto)
        {
            // 1. Get user cart and items
            var cart = await _context.Carts
                .Include(c => c.CartItems)
                    .ThenInclude(ci => ci.Product)
                .FirstOrDefaultAsync(c => c.UserId == userId);

            if (cart == null || !cart.CartItems.Any())
            {
                throw new InvalidOperationException("Your shopping cart is empty.");
            }

            // 2. Validate stock and compute item totals
            decimal cartTotal = 0;
            foreach (var item in cart.CartItems)
            {
                if (item.Product == null || !item.Product.IsActive)
                {
                    throw new InvalidOperationException($"Product {item.ProductId} is no longer available.");
                }

                if (item.Product.Stock < item.Quantity)
                {
                    throw new InvalidOperationException($"Insufficient stock for product '{item.Product.Name}'. Available: {item.Product.Stock}");
                }

                decimal price = item.Product.DiscountPrice ?? item.Product.Price;
                cartTotal += price * item.Quantity;
            }

            // 3. Process Coupon
            decimal discount = 0;
            Coupon? coupon = null;
            if (!string.IsNullOrEmpty(dto.CouponCode))
            {
                var validationResult = await _couponService.ValidateCouponAsync(dto.CouponCode, cartTotal, userId);
                if (validationResult.IsValid)
                {
                    discount = validationResult.DiscountAmount;
                    coupon = await _context.Coupons.FirstOrDefaultAsync(c => c.Code == dto.CouponCode);
                }
                else
                {
                    throw new InvalidOperationException(validationResult.Message);
                }
            }

            decimal finalAmount = cartTotal - discount;
            if (finalAmount < 0) finalAmount = 0;

            // 4. Create Order
            var order = new Order
            {
                UserId = userId,
                OrderDate = DateTime.UtcNow,
                TotalAmount = finalAmount,
                Status = "Pending",
                ShippingAddress = dto.ShippingAddress,
                PaymentMethod = dto.PaymentMethod,
                PaymentStatus = "Unpaid",
                Notes = dto.Notes
            };

            _context.Orders.Add(order);
            await _context.SaveChangesAsync(); // Generates OrderId

            // 5. Create Order Items & Deduct Stock
            foreach (var item in cart.CartItems)
            {
                var product = item.Product!;
                decimal price = product.DiscountPrice ?? product.Price;

                var orderItem = new OrderItem
                {
                    OrderId = order.OrderId,
                    ProductId = item.ProductId,
                    Quantity = item.Quantity,
                    UnitPrice = price
                    // Subtotal is PERSISTED and computed in SQL Server
                };

                _context.OrderItems.Add(orderItem);

                // Deduct stock
                product.Stock -= item.Quantity;
            }

            // 6. Record Coupon Usage
            if (coupon != null)
            {
                var couponUsage = new CouponUsage
                {
                    CouponId = coupon.CouponId,
                    UserId = userId,
                    OrderId = order.OrderId,
                    DiscountAmount = discount,
                    UsedAt = DateTime.UtcNow
                };
                _context.CouponUsages.Add(couponUsage);
                
                // Increment used count
                coupon.UsedCount++;
            }

            // 7. Clear cart
            _context.CartItems.RemoveRange(cart.CartItems);
            cart.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            // 8. Trigger confirmation notification with product names
            string firstItemName = cart.CartItems.FirstOrDefault()?.Product?.Name ?? $"Order #{order.OrderId}";
            int extraItemCount = cart.CartItems.Count - 1;
            string cartSummary = extraItemCount > 0 ? $"'{firstItemName}' & {extraItemCount} more" : $"'{firstItemName}'";

            await _notificationService.CreateNotificationAsync(
                userId,
                $"{cartSummary} - Order Placed",
                $"Thank you for your order! Your order for {cartSummary} (Order #{order.OrderId}) has been placed successfully.",
                "OrderPlaced",
                $"/Order/Details/{order.OrderId}"
            );

            // Send Order Confirmation Email with full items and products
            var orderUser = await _context.Users.FirstOrDefaultAsync(u => u.UserId == userId);
            if (orderUser != null)
            {
                var fullOrder = await _context.Orders
                    .Include(o => o.OrderItems)
                        .ThenInclude(oi => oi.Product)
                    .FirstOrDefaultAsync(o => o.OrderId == order.OrderId);

                if (fullOrder != null)
                {
                    try
                    {
                        await _emailService.SendOrderConfirmationAsync(fullOrder, orderUser);
                    }
                    catch
                    {
                        // Ensure order creation succeeds even if email provider encounters temporary network issues
                    }
                }
            }

            return await GetOrderByIdAsync(order.OrderId, userId, "Customer");
        }

        public async Task<OrderResponseDto?> GetOrderByIdAsync(int orderId, string userId, string role)
        {
            var query = _context.Orders
                .Include(o => o.OrderItems)
                    .ThenInclude(oi => oi.Product)
                .Include(o => o.User)
                .AsQueryable();

            // Customers can only see their own orders
            if (role.Equals("Customer", StringComparison.OrdinalIgnoreCase))
            {
                query = query.Where(o => o.UserId == userId);
            }

            var order = await query.FirstOrDefaultAsync(o => o.OrderId == orderId);
            if (order == null) return null;

            return new OrderResponseDto
            {
                OrderId = order.OrderId,
                UserId = order.UserId,
                UserFullName = order.User?.FullName ?? "Unknown",
                UserEmail = order.User?.Email ?? string.Empty,
                OrderDate = order.OrderDate,
                TotalAmount = order.TotalAmount,
                Status = order.Status,
                ShippingAddress = order.ShippingAddress,
                PaymentMethod = order.PaymentMethod,
                PaymentStatus = order.PaymentStatus,
                Notes = order.Notes,
                OrderItems = order.OrderItems.Select(oi => new OrderItemResponseDto
                {
                    OrderItemId = oi.OrderItemId,
                    ProductId = oi.ProductId,
                    ProductName = oi.Product?.Name ?? "Unknown Product",
                    ProductImageUrl = oi.Product?.ImageUrl,
                    Quantity = oi.Quantity,
                    UnitPrice = oi.UnitPrice,
                    Subtotal = oi.Subtotal
                }).ToList()
            };
        }

        public async Task<List<OrderResponseDto>> GetMyOrdersAsync(string userId)
        {
            return await _context.Orders
                .Include(o => o.OrderItems)
                    .ThenInclude(oi => oi.Product)
                .Include(o => o.User)
                .Where(o => o.UserId == userId)
                .OrderByDescending(o => o.OrderDate)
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
                    Notes = o.Notes,
                    OrderItems = o.OrderItems.Select(oi => new OrderItemResponseDto
                    {
                        OrderItemId = oi.OrderItemId,
                        ProductId = oi.ProductId,
                        ProductName = oi.Product != null ? oi.Product.Name : "Unknown Product",
                        ProductImageUrl = oi.Product != null ? oi.Product.ImageUrl : null,
                        Quantity = oi.Quantity,
                        UnitPrice = oi.UnitPrice,
                        Subtotal = oi.Subtotal
                    }).ToList()
                }).ToListAsync();
        }

        public async Task<List<OrderResponseDto>> GetAllOrdersAsync(string? status)
        {
            var query = _context.Orders
                .Include(o => o.OrderItems)
                    .ThenInclude(oi => oi.Product)
                .Include(o => o.User)
                .AsQueryable();

            if (!string.IsNullOrEmpty(status))
            {
                query = query.Where(o => o.Status == status);
            }

            return await query
                .OrderByDescending(o => o.OrderDate)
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
                    Notes = o.Notes,
                    OrderItems = o.OrderItems.Select(oi => new OrderItemResponseDto
                    {
                        OrderItemId = oi.OrderItemId,
                        ProductId = oi.ProductId,
                        ProductName = oi.Product != null ? oi.Product.Name : "Unknown Product",
                        ProductImageUrl = oi.Product != null ? oi.Product.ImageUrl : null,
                        Quantity = oi.Quantity,
                        UnitPrice = oi.UnitPrice,
                        Subtotal = oi.Subtotal
                    }).ToList()
                }).ToListAsync();
        }

        public async Task<bool> UpdateOrderStatusAsync(int orderId, string status, string? trackingCourier = null, string? trackingNumber = null)
        {
            var order = await _context.Orders
                .Include(o => o.OrderItems)
                    .ThenInclude(oi => oi.Product)
                .FirstOrDefaultAsync(o => o.OrderId == orderId);

            if (order == null) return false;

            // Normalize casing
            string currentStatus = order.Status.Trim();
            string targetStatus = status.Trim();

            if (string.Equals(currentStatus, targetStatus, StringComparison.OrdinalIgnoreCase))
            {
                // If status is same but new tracking info is provided, update notes
                if (targetStatus.Equals("Shipped", StringComparison.OrdinalIgnoreCase) && (!string.IsNullOrWhiteSpace(trackingCourier) || !string.IsNullOrWhiteSpace(trackingNumber)))
                {
                    string trackingTag = $"[Tracking: {(string.IsNullOrWhiteSpace(trackingCourier) ? "Standard" : trackingCourier.Trim())} - {(string.IsNullOrWhiteSpace(trackingNumber) ? "N/A" : trackingNumber.Trim())}]";
                    order.Notes = string.IsNullOrEmpty(order.Notes) ? trackingTag : $"{order.Notes} | {trackingTag}";
                    await _context.SaveChangesAsync();
                }
                return true;
            }

            // Strictly allowed forward state transitions in e-commerce
            var allowedTransitions = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase)
            {
                { "Pending", new List<string> { "Processing", "Cancelled" } },
                { "Processing", new List<string> { "Shipped", "Cancelled" } },
                { "Shipped", new List<string> { "Delivered", "Cancelled" } },
                { "Delivered", new List<string>() }, // Terminal state
                { "Cancelled", new List<string>() }  // Terminal state
            };

            if (allowedTransitions.TryGetValue(currentStatus, out var nextAllowed))
            {
                if (!nextAllowed.Any(s => s.Equals(targetStatus, StringComparison.OrdinalIgnoreCase)))
                {
                    throw new InvalidOperationException(
                        $"Invalid state transition: Cannot change Order #{order.OrderId} from '{currentStatus}' to '{targetStatus}'.");
                }
            }
            else
            {
                throw new InvalidOperationException($"Current order status '{currentStatus}' is invalid or terminal.");
            }

            // Guard: Cannot ship an online payment order (UPI/Card/NetBanking) if payment is still Unpaid!
            if (targetStatus.Equals("Shipped", StringComparison.OrdinalIgnoreCase) &&
                !order.PaymentMethod.Equals("COD", StringComparison.OrdinalIgnoreCase) &&
                order.PaymentStatus.Equals("Unpaid", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException(
                    $"Cannot ship Order #{order.OrderId}: Payment method is '{order.PaymentMethod}' and status is 'Unpaid'. Online payments must be confirmed before dispatching.");
            }

            // Record tracking details if shipped
            if (targetStatus.Equals("Shipped", StringComparison.OrdinalIgnoreCase) && (!string.IsNullOrWhiteSpace(trackingCourier) || !string.IsNullOrWhiteSpace(trackingNumber)))
            {
                string trackingTag = $"[Tracking: {(string.IsNullOrWhiteSpace(trackingCourier) ? "Standard" : trackingCourier.Trim())} - {(string.IsNullOrWhiteSpace(trackingNumber) ? "N/A" : trackingNumber.Trim())}]";
                order.Notes = string.IsNullOrEmpty(order.Notes) ? trackingTag : $"{order.Notes} | {trackingTag}";
            }

            // Restore product inventory on cancellation
            if (targetStatus.Equals("Cancelled", StringComparison.OrdinalIgnoreCase) &&
                !currentStatus.Equals("Cancelled", StringComparison.OrdinalIgnoreCase))
            {
                if (order.OrderItems != null)
                {
                    foreach (var item in order.OrderItems)
                    {
                        if (item.Product != null)
                        {
                            item.Product.Stock += item.Quantity;
                        }
                    }
                }
            }

            // Auto-mark COD as Paid on delivery
            if (targetStatus.Equals("Delivered", StringComparison.OrdinalIgnoreCase) && 
                order.PaymentStatus.Equals("Unpaid", StringComparison.OrdinalIgnoreCase))
            {
                order.PaymentStatus = "Paid";
            }

            order.Status = targetStatus;
            await _context.SaveChangesAsync();

            // Trigger notification to user with product name instead of generic Order ID
            string productSummary = GetOrderProductSummary(order);

            await _notificationService.CreateNotificationAsync(
                order.UserId,
                $"{productSummary} - {targetStatus}",
                $"Your order for {productSummary} (Order #{order.OrderId}) has been updated to: {targetStatus}.",
                targetStatus.Equals("Cancelled", StringComparison.OrdinalIgnoreCase) ? "OrderCancelled" : "OrderShipped",
                $"/Order/Details/{order.OrderId}"
            );

            // Email for Shipped / Cancelled transitions
            var statusUser = await _context.Users.FirstOrDefaultAsync(u => u.UserId == order.UserId);
            if (statusUser != null)
            {
                if (targetStatus.Equals("Shipped", StringComparison.OrdinalIgnoreCase))
                {
                    string courier = string.IsNullOrWhiteSpace(trackingCourier) ? "ShopSphere Express Delivery" : trackingCourier.Trim();
                    string tracking = string.IsNullOrWhiteSpace(trackingNumber) ? $"EXP{order.OrderId:D6}IN" : trackingNumber.Trim();
                    try
                    {
                        await _emailService.SendShipmentTrackingAsync(order, statusUser, courier, tracking);
                    }
                    catch
                    {
                        // Ensure status update succeeds even if email provider encounters temporary network issues
                    }
                }
                else if (targetStatus.Equals("Cancelled", StringComparison.OrdinalIgnoreCase))
                {
                    try
                    {
                        await _emailService.SendOrderCancelledAsync(order, statusUser, order.Notes, order.PaymentStatus.Equals("Refunded", StringComparison.OrdinalIgnoreCase));
                    }
                    catch
                    {
                    }
                }
            }

            return true;
        }

        public async Task<bool> CancelOrderAsync(int orderId, string userId, string role, string? reason)
        {
            var query = _context.Orders
                .Include(o => o.OrderItems)
                    .ThenInclude(oi => oi.Product)
                .AsQueryable();

            if (role.Equals("Customer", StringComparison.OrdinalIgnoreCase))
            {
                query = query.Where(o => o.UserId == userId);
            }

            var order = await query.FirstOrDefaultAsync(o => o.OrderId == orderId);
            if (order == null) return false;

            if (order.Status.Equals("Cancelled", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            if (order.Status.Equals("Shipped", StringComparison.OrdinalIgnoreCase) || 
                order.Status.Equals("Delivered", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException($"Cannot cancel Order #{order.OrderId} because it has already been {order.Status.ToLower()}. Please request a return instead after delivery.");
            }

            // Restore product stock
            if (order.OrderItems != null)
            {
                foreach (var item in order.OrderItems)
                {
                    if (item.Product != null)
                    {
                        item.Product.Stock += item.Quantity;
                    }
                }
            }

            // If order was paid online, initiate refund record & mark refunded
            if (order.PaymentStatus.Equals("Paid", StringComparison.OrdinalIgnoreCase))
            {
                order.PaymentStatus = "Refunded";
                var payment = await _context.Payments.FirstOrDefaultAsync(p => p.OrderId == orderId && p.Status == "Captured");
                if (payment != null)
                {
                    payment.Status = "Refunded";
                }
            }

            order.Status = "Cancelled";

            string reasonText = string.IsNullOrWhiteSpace(reason) ? "Cancelled by user" : reason.Trim();
            string cancellationTag = $"[Cancelled: {reasonText}]";
            order.Notes = string.IsNullOrEmpty(order.Notes) ? cancellationTag : $"{order.Notes} | {cancellationTag}";

            await _context.SaveChangesAsync();

            string productSummary = GetOrderProductSummary(order);
            await _notificationService.CreateNotificationAsync(
                order.UserId,
                $"{productSummary} - Order Cancelled",
                $"Your order for {productSummary} (Order #{order.OrderId}) has been cancelled. Any deducted payment will be refunded.",
                "OrderCancelled",
                $"/Order/Details/{order.OrderId}"
            );

            // Cancellation Email
            var cancelUser = await _context.Users.FirstOrDefaultAsync(u => u.UserId == order.UserId);
            if (cancelUser != null)
            {
                bool isRefunded = order.PaymentStatus.Equals("Refunded", StringComparison.OrdinalIgnoreCase);
                try
                {
                    await _emailService.SendOrderCancelledAsync(order, cancelUser, reasonText, isRefunded);
                }
                catch
                {
                }
            }

            return true;
        }

        public async Task<bool> UpdateOrderPaymentStatusAsync(int orderId, string paymentStatus)
        {
            var order = await _context.Orders
                .Include(o => o.OrderItems)
                    .ThenInclude(oi => oi.Product)
                .FirstOrDefaultAsync(o => o.OrderId == orderId);

            if (order == null) return false;

            string targetPaymentStatus = paymentStatus.Trim();
            if (string.Equals(order.PaymentStatus, targetPaymentStatus, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            // E-Commerce Validation Rules for Payment Updates:
            if (targetPaymentStatus.Equals("Refunded", StringComparison.OrdinalIgnoreCase))
            {
                // Rule 1: A Delivered order cannot be refunded directly!
                if (order.Status.Equals("Delivered", StringComparison.OrdinalIgnoreCase))
                {
                    throw new InvalidOperationException(
                        $"Cannot directly mark Delivered Order #{order.OrderId} as 'Refunded'. In e-commerce, refunds for delivered orders must be processed through an approved Return Request in Manage Returns.");
                }

                // Rule 2: Cannot refund an order that was never paid!
                if (order.PaymentStatus.Equals("Unpaid", StringComparison.OrdinalIgnoreCase))
                {
                    throw new InvalidOperationException(
                        $"Cannot refund Order #{order.OrderId} because no payment was ever collected (Payment Status is Unpaid).");
                }

                // Also update corresponding Payment record if exists
                var payment = await _context.Payments.FirstOrDefaultAsync(p => p.OrderId == orderId && p.Status == "Captured");
                if (payment != null)
                {
                    payment.Status = "Refunded";
                }
            }
            else if (targetPaymentStatus.Equals("Paid", StringComparison.OrdinalIgnoreCase))
            {
                // If setting to Paid (e.g. COD collected or offline payment confirmed)
                var payment = await _context.Payments.FirstOrDefaultAsync(p => p.OrderId == orderId);
                if (payment != null && payment.Status != "Captured")
                {
                    payment.Status = "Captured";
                    payment.PaidAt = DateTime.UtcNow;
                }
            }

            order.PaymentStatus = targetPaymentStatus;
            await _context.SaveChangesAsync();

            // Trigger notification to user with product name
            string paymentProductSummary = GetOrderProductSummary(order);

            await _notificationService.CreateNotificationAsync(
                order.UserId,
                $"{paymentProductSummary} - Payment {targetPaymentStatus}",
                $"Payment status for {paymentProductSummary} (Order #{order.OrderId}) has been updated to: {targetPaymentStatus}.",
                "PaymentStatusUpdated",
                $"/Order/Details/{order.OrderId}"
            );

            return true;
        }

        private string GetOrderProductSummary(Order order)
        {
            if (order.OrderItems == null || !order.OrderItems.Any())
            {
                return $"Order #{order.OrderId}";
            }

            var firstItemName = order.OrderItems.FirstOrDefault()?.Product?.Name;
            if (string.IsNullOrEmpty(firstItemName))
            {
                return $"Order #{order.OrderId}";
            }

            int extraCount = order.OrderItems.Count - 1;
            return extraCount > 0 ? $"'{firstItemName}' & {extraCount} more" : $"'{firstItemName}'";
        }
    }
}
