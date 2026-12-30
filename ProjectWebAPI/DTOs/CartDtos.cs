using System.Collections.Generic;

namespace ProjectWebAPI.DTOs
{
    public class AddToCartDto
    {
        public int ProductId { get; set; }
        public int Quantity { get; set; } = 1;
    }

    public class UpdateCartItemDto
    {
        public int Quantity { get; set; }
    }

    public class CartItemResponseDto
    {
        public int CartItemId { get; set; }
        public int ProductId { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public string? ProductImageUrl { get; set; }
        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal? DiscountPrice { get; set; }
        
        // Effective price: DiscountPrice if set, otherwise UnitPrice
        public decimal Price => DiscountPrice ?? UnitPrice;
        public decimal Subtotal => Quantity * Price;
    }

    public class CartResponseDto
    {
        public int CartId { get; set; }
        public string UserId { get; set; } = string.Empty;
        public List<CartItemResponseDto> CartItems { get; set; } = new();
        public decimal TotalAmount { get; set; }
    }
}
