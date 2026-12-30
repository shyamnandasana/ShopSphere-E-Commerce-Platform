using System;
using System.Collections.Generic;

namespace ProjectWebAPI.DTOs
{
    public class OrderCreateDto
    {
        public string ShippingAddress { get; set; } = string.Empty;
        public string PaymentMethod { get; set; } = string.Empty; // COD | UPI | Card | NetBanking
        public string? Notes { get; set; }
        public string? CouponCode { get; set; }
    }

    public class OrderItemResponseDto
    {
        public int OrderItemId { get; set; }
        public int ProductId { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public string? ProductImageUrl { get; set; }
        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal Subtotal { get; set; }
    }

    public class OrderResponseDto
    {
        public int OrderId { get; set; }
        public string UserId { get; set; } = string.Empty;
        public string UserFullName { get; set; } = string.Empty;
        public string UserEmail { get; set; } = string.Empty;
        public DateTime OrderDate { get; set; }
        public decimal TotalAmount { get; set; }
        public string Status { get; set; } = string.Empty;
        public string ShippingAddress { get; set; } = string.Empty;
        public string PaymentMethod { get; set; } = string.Empty;
        public string PaymentStatus { get; set; } = string.Empty;
        public string? Notes { get; set; }
        public List<OrderItemResponseDto> OrderItems { get; set; } = new();
    }

    public class OrderUpdateStatusDto
    {
        public string Status { get; set; } = string.Empty; // Pending | Processing | Shipped | Delivered | Cancelled
        public string? TrackingCourier { get; set; }
        public string? TrackingNumber { get; set; }
    }

    public class CancelOrderDto
    {
        public string? Reason { get; set; }
    }

    public class OrderUpdatePaymentStatusDto
    {
        public string PaymentStatus { get; set; } = string.Empty; // Unpaid | Paid | Refunded
    }
}
