using System;

namespace ProjectWebAPI.DTOs
{
    public class CouponValidateDto
    {
        public string Code { get; set; } = string.Empty;
        public decimal CartTotal { get; set; }
    }

    public class CouponValidateResponseDto
    {
        public bool IsValid { get; set; }
        public string Code { get; set; } = string.Empty;
        public decimal DiscountAmount { get; set; }
        public string Message { get; set; } = string.Empty;
    }

    public class CouponCreateDto
    {
        public string Code { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string DiscountType { get; set; } = "Percentage"; // Percentage | Fixed
        public decimal DiscountValue { get; set; }
        public decimal MinOrderAmount { get; set; } = 0;
        public decimal? MaxDiscount { get; set; }
        public int UsageLimit { get; set; } = 1;
        public DateTime ExpiryDate { get; set; }
        public bool IsActive { get; set; } = true;
    }

    public class CouponUpdateDto
    {
        public string Code { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string DiscountType { get; set; } = "Percentage"; // Percentage | Fixed
        public decimal DiscountValue { get; set; }
        public decimal MinOrderAmount { get; set; } = 0;
        public decimal? MaxDiscount { get; set; }
        public int UsageLimit { get; set; } = 1;
        public DateTime ExpiryDate { get; set; }
        public bool IsActive { get; set; } = true;
    }
}
