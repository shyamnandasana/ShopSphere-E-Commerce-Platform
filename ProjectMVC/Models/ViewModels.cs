using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace ProjectMVC.Models
{
    public class RegisterViewModel
    {
        [Required(ErrorMessage = "Full Name is required.")]
        [StringLength(100, ErrorMessage = "Full Name cannot exceed 100 characters.")]
        [Display(Name = "Full Name")]
        public string FullName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Email Address is required.")]
        [EmailAddress(ErrorMessage = "Please enter a valid email address.")]
        [DataType(DataType.EmailAddress)]
        [Display(Name = "Email Address")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Password is required.")]
        [MinLength(6, ErrorMessage = "Password must be at least 6 characters long.")]
        [DataType(DataType.Password)]
        [Display(Name = "Password")]
        public string Password { get; set; } = string.Empty;

        [Required(ErrorMessage = "Phone Number is required.")]
        [RegularExpression(@"^[6-9]\d{9}$", ErrorMessage = "Please enter a valid 10-digit mobile number (e.g., 9876543210).")]
        [Display(Name = "Phone Number")]
        public string? PhoneNumber { get; set; }

        public string Role { get; set; } = "Customer";

        [Required(ErrorMessage = "Email verification OTP is required.")]
        [StringLength(6, MinimumLength = 6, ErrorMessage = "OTP must be 6 digits.")]
        [Display(Name = "6-Digit OTP")]
        public string? OtpCode { get; set; }
    }

    public class SendOtpViewModel
    {
        public string Email { get; set; } = string.Empty;
    }

    public class LoginViewModel
    {
        [Required(ErrorMessage = "Email Address is required.")]
        [EmailAddress(ErrorMessage = "Please enter a valid email address.")]
        [DataType(DataType.EmailAddress)]
        [Display(Name = "Email Address")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Password is required.")]
        [DataType(DataType.Password)]
        [Display(Name = "Password")]
        public string Password { get; set; } = string.Empty;
    }

    public class ForgotPasswordViewModel
    {
        [Required(ErrorMessage = "Email Address is required.")]
        [EmailAddress(ErrorMessage = "Please enter a valid email address.")]
        [DataType(DataType.EmailAddress)]
        [Display(Name = "Email Address")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "6-Digit OTP is required.")]
        [StringLength(6, MinimumLength = 6, ErrorMessage = "OTP must be exactly 6 digits.")]
        [Display(Name = "6-Digit OTP")]
        public string OtpCode { get; set; } = string.Empty;

        [Required(ErrorMessage = "New password is required.")]
        [MinLength(6, ErrorMessage = "Password must be at least 6 characters long.")]
        [DataType(DataType.Password)]
        [Display(Name = "New Password")]
        public string NewPassword { get; set; } = string.Empty;

        [Required(ErrorMessage = "Confirm password is required.")]
        [DataType(DataType.Password)]
        [Compare("NewPassword", ErrorMessage = "New password and confirm password do not match.")]
        [Display(Name = "Confirm Password")]
        public string ConfirmPassword { get; set; } = string.Empty;
    }

    public class AuthResponseViewModel
    {
        public string Token { get; set; } = string.Empty;
        public string UserId { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;
        public bool IsNewUser { get; set; } = false;
    }

    // --- ADDRESS VIEWS ---
    public class AddressViewModel
    {
        public int AddressId { get; set; }
        public string UserId { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string PhoneNumber { get; set; } = string.Empty;
        public string FullAddress { get; set; } = string.Empty;
        public string? Landmark { get; set; }
        public decimal Latitude { get; set; }
        public decimal Longitude { get; set; }
        public string City { get; set; } = string.Empty;
        public string State { get; set; } = string.Empty;
        public string PostalCode { get; set; } = string.Empty;
        public bool IsDefault { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class AddressCreateViewModel
    {
        public int AddressId { get; set; }

        [StringLength(100)]
        [Display(Name = "Contact Person Name")]
        public string? FullName { get; set; }

        [StringLength(20)]
        [Display(Name = "Contact Phone")]
        public string? PhoneNumber { get; set; }

        [Required(ErrorMessage = "Please select a location on the map to set your full address.")]
        [StringLength(500)]
        [Display(Name = "Full Address")]
        public string FullAddress { get; set; } = string.Empty;

        [StringLength(200)]
        [Display(Name = "Landmark / Apartment / Floor")]
        public string? Landmark { get; set; }

        [Required(ErrorMessage = "Latitude coordinate is required.")]
        [Range(-90.0, 90.0, ErrorMessage = "Invalid latitude coordinate.")]
        public decimal Latitude { get; set; }

        [Required(ErrorMessage = "Longitude coordinate is required.")]
        [Range(-180.0, 180.0, ErrorMessage = "Invalid longitude coordinate.")]
        public decimal Longitude { get; set; }

        [Required(ErrorMessage = "City is required.")]
        [StringLength(100)]
        public string City { get; set; } = string.Empty;

        [Required(ErrorMessage = "State is required.")]
        [StringLength(100)]
        public string State { get; set; } = string.Empty;

        [Required(ErrorMessage = "PIN / Postal code is required.")]
        [StringLength(20)]
        [Display(Name = "Postal / PIN Code")]
        public string PostalCode { get; set; } = string.Empty;

        [Display(Name = "Set as default shipping address")]
        public bool IsDefault { get; set; } = false;
    }

    // --- PRODUCT VIEWS ---
    public class CategoryViewModel
    {
        public int CategoryId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string? ImageUrl { get; set; }
        public bool IsActive { get; set; }
        public DateTime CreatedAt { get; set; }
        public int ProductCount { get; set; }
    }

    public class ProductImageViewModel
    {
        public int ImageId { get; set; }
        public string ImageUrl { get; set; } = string.Empty;
        public string? AltText { get; set; }
        public bool IsMain { get; set; }
        public int SortOrder { get; set; }
    }

    public class ReviewViewModel
    {
        public int ReviewId { get; set; }
        public string UserId { get; set; } = string.Empty;
        public string UserFullName { get; set; } = string.Empty;
        public int Rating { get; set; }
        public string? Comment { get; set; }
        public DateTime CreatedAt { get; set; }
        public bool IsVerifiedBuyer { get; set; } = false;
    }

    public class ReviewCreateViewModel
    {
        public int Rating { get; set; }
        public string? Comment { get; set; }
    }

    public class ProductViewModel
    {
        public int ProductId { get; set; }
        public int CategoryId { get; set; }
        public string CategoryName { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public decimal Price { get; set; }
        public decimal? DiscountPrice { get; set; }
        public int Stock { get; set; }
        public string? ImageUrl { get; set; }
        public string? Brand { get; set; }
        public decimal Rating { get; set; }
        public bool IsActive { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public List<ProductImageViewModel> ProductImages { get; set; } = new();
        public List<ReviewViewModel> Reviews { get; set; } = new();
    }

    public class ProductCreateViewModel
    {
        public int CategoryId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public decimal Price { get; set; }
        public decimal? DiscountPrice { get; set; }
        public int Stock { get; set; }
        public string? ImageUrl { get; set; }
        public string? Brand { get; set; }
        public bool IsActive { get; set; } = true;
        public IFormFile? ImageFile { get; set; }
    }

    public class ProductListWithPagingViewModel
    {
        public List<ProductViewModel> Products { get; set; } = new();
        public int TotalCount { get; set; }
        public int Page { get; set; }
        public int PageSize { get; set; }
    }

    // --- CART VIEWS ---
    public class AddToCartViewModel
    {
        public int ProductId { get; set; }
        public int Quantity { get; set; }
    }

    public class UpdateCartItemViewModel
    {
        public int Quantity { get; set; }
    }

    public class CartItemViewModel
    {
        public int CartItemId { get; set; }
        public int ProductId { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public string? ProductImageUrl { get; set; }
        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal? DiscountPrice { get; set; }
        public decimal Price { get; set; }
        public decimal Subtotal { get; set; }
    }

    public class CartViewModel
    {
        public int CartId { get; set; }
        public string UserId { get; set; } = string.Empty;
        public List<CartItemViewModel> CartItems { get; set; } = new();
        public decimal TotalAmount { get; set; }
    }

    // --- ORDER VIEWS ---
    public class OrderCreateViewModel
    {
        public string ShippingAddress { get; set; } = string.Empty;
        public string PaymentMethod { get; set; } = "COD"; // COD, Razorpay
        public string? Notes { get; set; }
        public string? CouponCode { get; set; }
    }

    public class OrderItemViewModel
    {
        public int OrderItemId { get; set; }
        public int ProductId { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public string? ProductImageUrl { get; set; }
        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal Subtotal { get; set; }
    }

    public class OrderViewModel
    {
        public int OrderId { get; set; }
        public string UserId { get; set; } = string.Empty;
        public string UserFullName { get; set; } = string.Empty;
        public string UserEmail { get; set; } = string.Empty;
        public DateTime OrderDate { get; set; }
        public decimal TotalAmount { get; set; }
        public string Status { get; set; } = string.Empty;
        public string ShippingAddress { get; set; } = string.Empty;
        public string PaymentMethod { get; set; } = string.Empty;
        public string PaymentStatus { get; set; } = string.Empty;
        public string? Notes { get; set; }
        public List<OrderItemViewModel> OrderItems { get; set; } = new();
    }

    public class OrderUpdateStatusViewModel
    {
        public string Status { get; set; } = string.Empty;
        public string? TrackingCourier { get; set; }
        public string? TrackingNumber { get; set; }
    }

    public class OrderUpdatePaymentStatusViewModel
    {
        public string PaymentStatus { get; set; } = string.Empty; // Unpaid | Paid | Refunded
    }

    // --- PAYMENT VIEWS ---
    public class PaymentCreateOrderViewModel
    {
        public int OrderId { get; set; }
    }

    public class PaymentVerifyViewModel
    {
        public string RazorpayOrderId { get; set; } = string.Empty;
        public string RazorpayPaymentId { get; set; } = string.Empty;
        public string RazorpaySignature { get; set; } = string.Empty;
    }

    public class RazorpayOrderResponseViewModel
    {
        public string RazorpayOrderId { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public string Currency { get; set; } = "INR";
        public string KeyId { get; set; } = string.Empty;
        public int OrderId { get; set; }
    }

    // --- COUPON VIEWS ---
    public class CouponValidateViewModel
    {
        public string Code { get; set; } = string.Empty;
        public decimal CartTotal { get; set; }
    }

    public class CouponValidateResponseViewModel
    {
        public bool IsValid { get; set; }
        public string Code { get; set; } = string.Empty;
        public decimal DiscountAmount { get; set; }
        public string Message { get; set; } = string.Empty;
    }

    public class CouponViewModel
    {
        public int CouponId { get; set; }
        public string Code { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string DiscountType { get; set; } = string.Empty;
        public decimal DiscountValue { get; set; }
        public decimal MinOrderAmount { get; set; }
        public decimal? MaxDiscount { get; set; }
        public int UsageLimit { get; set; }
        public int UsedCount { get; set; }
        public bool IsActive { get; set; }
        public DateTime ExpiryDate { get; set; }
        public DateTime CreatedAt { get; set; }
        public bool IsOfferSent { get; set; }
    }

    public class CouponCreateViewModel
    {
        public string Code { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string DiscountType { get; set; } = "Percentage";
        public decimal DiscountValue { get; set; }
        public decimal MinOrderAmount { get; set; }
        public decimal? MaxDiscount { get; set; }
        public int UsageLimit { get; set; } = 1;
        public DateTime ExpiryDate { get; set; }
        public bool IsActive { get; set; } = true;
    }

    public class CouponEditViewModel
    {
        public int CouponId { get; set; }
        public string Code { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string DiscountType { get; set; } = "Percentage";
        public decimal DiscountValue { get; set; }
        public decimal MinOrderAmount { get; set; }
        public decimal? MaxDiscount { get; set; }
        public int UsageLimit { get; set; } = 1;
        public DateTime ExpiryDate { get; set; }
        public bool IsActive { get; set; } = true;
    }

    // --- WISHLIST VIEWS ---
    public class WishlistResponseViewModel
    {
        public int WishlistId { get; set; }
        public int ProductId { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public string? ProductImageUrl { get; set; }
        public decimal Price { get; set; }
        public decimal? DiscountPrice { get; set; }
        public string? Brand { get; set; }
    }

    // --- RETURN VIEWS ---
    public class ReturnCreateViewModel
    {
        public int OrderId { get; set; }
        public string Reason { get; set; } = string.Empty;
        public string ReturnType { get; set; } = "Refund";
    }

    public class ReturnStatusUpdateViewModel
    {
        public string Status { get; set; } = string.Empty;
        public string? AdminNote { get; set; }
    }

    public class ReturnResponseViewModel
    {
        public int ReturnId { get; set; }
        public int OrderId { get; set; }
        public string UserId { get; set; } = string.Empty;
        public string UserFullName { get; set; } = string.Empty;
        public string Reason { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public string ReturnType { get; set; } = string.Empty;
        public DateTime RequestedAt { get; set; }
        public DateTime? ResolvedAt { get; set; }
        public string? AdminNote { get; set; }
        public decimal? RefundAmount { get; set; }
        public string? RefundStatus { get; set; }
    }

    // --- NOTIFICATION VIEWS ---
    public class NotificationResponseViewModel
    {
        public int NotificationId { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public string Type { get; set; } = string.Empty;
        public bool IsRead { get; set; }
        public string? RedirectUrl { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    // --- ADMIN CUSTOMER VIEWS ---
    public class CustomerViewModel
    {
        public string UserId { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string? PhoneNumber { get; set; }
        public string Role { get; set; } = string.Empty;
        public bool IsActive { get; set; }
        public string? GoogleId { get; set; }
        public DateTime CreatedAt { get; set; }
        public int TotalOrders { get; set; }
        public decimal TotalSpent { get; set; }
        public int AddressCount { get; set; }
    }

    public class CustomerDetailsViewModel
    {
        public CustomerViewModel Customer { get; set; } = new();
        public List<OrderViewModel> Orders { get; set; } = new();
        public List<AddressViewModel> Addresses { get; set; } = new();
    }

    // --- ADMIN DASHBOARD ---
    public class AdminDashboardViewModel
    {
        public int TotalProducts { get; set; }
        public int TotalCategories { get; set; }
        public int TotalOrders { get; set; }
        public decimal TotalRevenue { get; set; }
        public int TotalPendingReturns { get; set; }
        public int TotalCustomers { get; set; }
        public List<OrderViewModel> RecentOrders { get; set; } = new();
    }

    // --- ADMIN REVIEWS ---
    public class AdminReviewViewModel
    {
        public int ReviewId { get; set; }
        public int ProductId { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public string? ProductImageUrl { get; set; }
        public string? CategoryName { get; set; }
        public string UserId { get; set; } = string.Empty;
        public string UserFullName { get; set; } = string.Empty;
        public string UserEmail { get; set; } = string.Empty;
        public int Rating { get; set; }
        public string? Comment { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class AdminManageReviewsViewModel
    {
        public List<AdminReviewViewModel> Reviews { get; set; } = new();
        public int TotalReviews { get; set; }
        public double AverageRating { get; set; }
        public int FiveStarCount { get; set; }
        public int FourStarCount { get; set; }
        public int ThreeStarCount { get; set; }
        public int TwoStarCount { get; set; }
        public int OneStarCount { get; set; }
        public string? Search { get; set; }
        public int? RatingFilter { get; set; }
    }

    // --- USER PROFILE & PASSWORD ---
    public class UserProfileViewModel
    {
        public string UserId { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string? PhoneNumber { get; set; }
        public string Role { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public int TotalOrders { get; set; }
        public decimal TotalSpent { get; set; }
        public int TotalAddresses { get; set; }
    }

    public class UpdateProfileViewModel
    {
        [Required(ErrorMessage = "Full Name is required.")]
        [StringLength(100, ErrorMessage = "Full Name cannot exceed 100 characters.")]
        [Display(Name = "Full Name")]
        public string FullName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Phone number is required.")]
        [RegularExpression(@"^[6-9]\d{9}$", ErrorMessage = "Please enter a valid 10-digit mobile number (e.g. 9876543210).")]
        [Display(Name = "Mobile Number")]
        public string PhoneNumber { get; set; } = string.Empty;
    }

    public class ChangePasswordViewModel
    {
        [Required(ErrorMessage = "Current password is required.")]
        [DataType(DataType.Password)]
        [Display(Name = "Current Password")]
        public string CurrentPassword { get; set; } = string.Empty;

        [Required(ErrorMessage = "New password is required.")]
        [MinLength(6, ErrorMessage = "New password must be at least 6 characters long.")]
        [DataType(DataType.Password)]
        [Display(Name = "New Password")]
        public string NewPassword { get; set; } = string.Empty;

        [Required(ErrorMessage = "Confirm new password is required.")]
        [Compare("NewPassword", ErrorMessage = "New password and confirmation do not match.")]
        [DataType(DataType.Password)]
        [Display(Name = "Confirm New Password")]
        public string ConfirmNewPassword { get; set; } = string.Empty;
    }

    public class CancelOrderViewModel
    {
        public int OrderId { get; set; }
        public string? Reason { get; set; }
    }

    // --- DASHBOARD CHARTS ---
    public class MonthlyTrendItem
    {
        public string Month { get; set; } = string.Empty;
        public decimal Revenue { get; set; }
        public int OrderCount { get; set; }
    }

    public class CategorySalesItem
    {
        public string CategoryName { get; set; } = string.Empty;
        public decimal TotalSales { get; set; }
        public int ItemsSold { get; set; }
    }

    public class OrderStatusItem
    {
        public string Status { get; set; } = string.Empty;
        public int Count { get; set; }
    }

    public class AdminDashboardChartsViewModel
    {
        public List<MonthlyTrendItem> MonthlyTrend { get; set; } = new();
        public List<CategorySalesItem> CategorySales { get; set; } = new();
        public List<OrderStatusItem> OrderStatuses { get; set; } = new();
    }
}
