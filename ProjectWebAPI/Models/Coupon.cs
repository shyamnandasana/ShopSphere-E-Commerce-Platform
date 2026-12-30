using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ProjectWebAPI.Models
{
    public class Coupon
    {
        [Key]
        public int CouponId { get; set; }

        [Required]
        [StringLength(50)]
        public string Code { get; set; } = string.Empty;

        [StringLength(250)]
        public string? Description { get; set; }

        [Required]
        [StringLength(50)]
        public string DiscountType { get; set; } = "Percentage"; // Percentage | FixedAmount | FreeShipping

        [Required]
        [Column(TypeName = "decimal(10,2)")]
        public decimal DiscountValue { get; set; }

        [Column(TypeName = "decimal(10,2)")]
        public decimal MinOrderAmount { get; set; } = 0;

        [Column(TypeName = "decimal(10,2)")]
        public decimal? MaxDiscount { get; set; }

        public int UsageLimit { get; set; } = 100;

        public int UsedCount { get; set; } = 0;

        public bool IsActive { get; set; } = true;

        public bool IsPublic { get; set; } = true;

        public DateTime ExpiryDate { get; set; } = DateTime.UtcNow.AddMonths(1);

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        [NotMapped]
        public bool IsOfferSent { get; set; } = false;

        // Navigation Properties
        public ICollection<CouponUsage> CouponUsages { get; set; } = new List<CouponUsage>();
    }
}