using System;

namespace ProjectWebAPI.Models
{
    public class Wishlist
    {
        public int WishlistId { get; set; }
        public string UserId { get; set; } = string.Empty;
        public int ProductId { get; set; }
        public DateTime AddedAt { get; set; } = DateTime.UtcNow;

        // Navigation Properties
        public User? User { get; set; }
        public Product? Product { get; set; }
    }
}
