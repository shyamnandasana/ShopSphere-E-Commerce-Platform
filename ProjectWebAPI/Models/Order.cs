using System;
using System.Collections.Generic;

namespace ProjectWebAPI.Models
{
    public class Order
    {
        public int OrderId { get; set; }
        public string UserId { get; set; } = string.Empty;
        public DateTime OrderDate { get; set; } = DateTime.UtcNow;
        public decimal TotalAmount { get; set; }
        public string Status { get; set; } = "Pending"; // Pending | Processing | Shipped | Delivered | Cancelled
        public string ShippingAddress { get; set; } = string.Empty;
        public string PaymentMethod { get; set; } = string.Empty; // COD | UPI | Card | NetBanking
        public string PaymentStatus { get; set; } = "Unpaid"; // Unpaid | Paid | Refunded
        public string? Notes { get; set; }

        // Navigation Properties
        public User? User { get; set; }
        public ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();
        public ICollection<Payment> Payments { get; set; } = new List<Payment>();
        public ICollection<CouponUsage> CouponUsages { get; set; } = new List<CouponUsage>();
        public ICollection<Return> Returns { get; set; } = new List<Return>();
    }
}
