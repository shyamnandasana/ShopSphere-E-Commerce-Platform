using System;
using System.Collections.Generic;

namespace ProjectWebAPI.Models
{
    public class Payment
    {
        public int PaymentId { get; set; }
        public int OrderId { get; set; }
        public string UserId { get; set; } = string.Empty;
        public string RazorpayOrderId { get; set; } = string.Empty;
        public string? RazorpayPaymentId { get; set; }
        public string? RazorpaySignature { get; set; }
        public decimal Amount { get; set; }
        public string Currency { get; set; } = "INR";
        public string? Method { get; set; } // upi | card | netbanking
        public string Status { get; set; } = "Created"; // Created | Authorized | Captured | Failed | Refunded
        public DateTime? PaidAt { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // Navigation Properties
        public Order? Order { get; set; }
        public User? User { get; set; }
        public ICollection<Refund> Refunds { get; set; } = new List<Refund>();
    }
}
