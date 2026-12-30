using System;

namespace ProjectWebAPI.DTOs
{
    public class ReturnCreateDto
    {
        public int OrderId { get; set; }
        public string Reason { get; set; } = string.Empty;
        public string ReturnType { get; set; } = "Refund"; // Refund | Replacement
    }

    public class ReturnStatusUpdateDto
    {
        public string Status { get; set; } = string.Empty; // Approved | Rejected | Picked | Refunded
        public string? AdminNote { get; set; }
    }

    public class ReturnResponseDto
    {
        public int ReturnId { get; set; }
        public int OrderId { get; set; }
        public string UserId { get; set; } = string.Empty;
        public string UserFullName { get; set; } = string.Empty;
        public string Reason { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty; // Requested | Approved | Rejected | Picked | Refunded
        public string ReturnType { get; set; } = string.Empty;
        public DateTime RequestedAt { get; set; }
        public DateTime? ResolvedAt { get; set; }
        public string? AdminNote { get; set; }
        public decimal? RefundAmount { get; set; }
        public string? RefundStatus { get; set; }
    }
}
