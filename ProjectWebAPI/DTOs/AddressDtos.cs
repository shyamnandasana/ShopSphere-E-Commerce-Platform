using System.ComponentModel.DataAnnotations;

namespace ProjectWebAPI.DTOs
{
    public class AddressCreateDto
    {
        [StringLength(100)]
        public string? FullName { get; set; }

        [StringLength(20)]
        public string? PhoneNumber { get; set; }

        [Required(ErrorMessage = "Full address is required.")]
        [StringLength(500)]
        public string FullAddress { get; set; } = string.Empty;

        [StringLength(200)]
        public string? Landmark { get; set; }

        [Required(ErrorMessage = "Latitude is required.")]
        public decimal Latitude { get; set; }

        [Required(ErrorMessage = "Longitude is required.")]
        public decimal Longitude { get; set; }

        [Required(ErrorMessage = "City is required.")]
        [StringLength(100)]
        public string City { get; set; } = string.Empty;

        [Required(ErrorMessage = "State is required.")]
        [StringLength(100)]
        public string State { get; set; } = string.Empty;

        [Required(ErrorMessage = "Postal / PIN code is required.")]
        [StringLength(20)]
        public string PostalCode { get; set; } = string.Empty;

        public bool IsDefault { get; set; } = false;
    }
}
