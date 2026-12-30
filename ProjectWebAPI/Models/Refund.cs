using System;

namespace ProjectWebAPI.Models
{
    public class Refund
    {
        public int RefundId { get; set; }
        public int ReturnId { get; set; }
        public int PaymentId { get; set; }
        public string? RazorpayRefundId { get; set; }
        public decimal Amount { get; set; }
        public string Status { get; set; } = "Pending"; // Pending | Processed | Failed
        public DateTime? RefundedAt { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // Navigation Properties
        public Return? Return { get; set; }
        public Payment? Payment { get; set; }
    }
}
