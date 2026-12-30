using System;

namespace ProjectWebAPI.Models
{
    public class Return
    {
        public int ReturnId { get; set; }
        public int OrderId { get; set; }
        public string UserId { get; set; } = string.Empty;
        public string Reason { get; set; } = string.Empty;
        public string Status { get; set; } = "Requested"; // Requested | Approved | Rejected | Picked | Refunded
        public string ReturnType { get; set; } = "Refund"; // Refund | Replacement
        public DateTime RequestedAt { get; set; } = DateTime.UtcNow;
        public DateTime? ResolvedAt { get; set; }
        public string? AdminNote { get; set; }

        // Navigation Properties
        public Order? Order { get; set; }
        public User? User { get; set; }
        public Refund? Refund { get; set; }
    }
}
