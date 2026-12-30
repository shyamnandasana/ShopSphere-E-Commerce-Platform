using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ProjectWebAPI.Models
{
    public class CouponUsage
    {
        [Key]
        public int CouponUsageId { get; set; }

        public int CouponId { get; set; }

        [Required]
        public string UserId { get; set; } = string.Empty;

        public int? OrderId { get; set; }

        [Column(TypeName = "decimal(10,2)")]
        public decimal DiscountAmount { get; set; }

        public DateTime UsedAt { get; set; } = DateTime.UtcNow;

        // Navigation Properties
        public Coupon? Coupon { get; set; }
        public User? User { get; set; }
        public Order? Order { get; set; }
    }
}
