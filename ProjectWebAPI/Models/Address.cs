using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ProjectWebAPI.Models
{
    public class Address
    {
        [Key]
        public int AddressId { get; set; }

        public string UserId { get; set; } = string.Empty;

        [StringLength(100)]
        public string FullName { get; set; } = string.Empty;

        [StringLength(20)]
        public string PhoneNumber { get; set; } = string.Empty;

        [StringLength(500)]
        public string FullAddress { get; set; } = string.Empty;

        [StringLength(200)]
        public string? Landmark { get; set; }

        [Column(TypeName = "decimal(18,8)")]
        public decimal Latitude { get; set; } = 0;

        [Column(TypeName = "decimal(18,8)")]
        public decimal Longitude { get; set; } = 0;

        [StringLength(200)]
        public string AddressLine1 { get; set; } = string.Empty;

        [StringLength(200)]
        public string? AddressLine2 { get; set; }

        [StringLength(100)]
        public string City { get; set; } = string.Empty;

        [StringLength(100)]
        public string State { get; set; } = string.Empty;

        [StringLength(20)]
        public string PostalCode { get; set; } = string.Empty;

        [StringLength(20)]
        public string PinCode { get; set; } = string.Empty;

        public bool IsDefault { get; set; } = false;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // Navigation Properties
        public User? User { get; set; }
    }
}
