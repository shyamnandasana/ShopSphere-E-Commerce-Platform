using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProjectWebAPI.DTOs;
using ProjectWebAPI.Services;

namespace ProjectWebAPI.Controllers
{
    [ApiController]
    [Route("api/coupons")]
    [Route("api/coupon")]
    [Authorize]
    public class CouponController : ControllerBase
    {
        private readonly CouponService _couponService;
        private readonly NotificationService _notificationService;

        public CouponController(CouponService couponService, NotificationService notificationService)
        {
            _couponService = couponService;
            _notificationService = notificationService;
        }

        [HttpPost("validate")]
        [Authorize(Roles = "Customer")]
        public async Task<IActionResult> ValidateCoupon([FromBody] CouponValidateDto dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId)) return Unauthorized();

            var result = await _couponService.ValidateCouponAsync(dto.Code, dto.CartTotal, userId);
            return Ok(result);
        }

        [HttpGet("available")]
        public async Task<IActionResult> GetAvailableCoupons()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var coupons = await _couponService.GetAvailableCouponsForCustomerAsync(userId);
            return Ok(coupons);
        }

        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> GetAllCoupons()
        {
            var coupons = await _couponService.GetCouponsAsync();
            return Ok(coupons);
        }

        [HttpGet("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> GetCouponById(int id)
        {
            var coupon = await _couponService.GetCouponByIdAsync(id);
            if (coupon == null)
            {
                return NotFound(new { message = "Coupon not found." });
            }
            return Ok(coupon);
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> CreateCoupon([FromBody] CouponCreateDto dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            var coupon = await _couponService.CreateCouponAsync(dto);
            return Ok(coupon);
        }

        [HttpPut("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> UpdateCoupon(int id, [FromBody] CouponUpdateDto dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            var updated = await _couponService.UpdateCouponAsync(id, dto);
            if (updated == null)
            {
                return NotFound(new { message = "Coupon not found." });
            }

            return Ok(updated);
        }

        [HttpPost("{id}/notify")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> BroadcastCouponNotification(int id)
        {
            var coupon = await _couponService.GetCouponByIdAsync(id);
            if (coupon == null || !coupon.IsActive)
            {
                return NotFound(new { message = "Active coupon not found." });
            }

            if (coupon.ExpiryDate < DateTime.UtcNow)
            {
                return BadRequest(new { message = $"Coupon '{coupon.Code}' has expired and cannot be notified." });
            }

            bool alreadySent = await _notificationService.HasCouponOfferBeenSentAsync(coupon);
            if (alreadySent)
            {
                return BadRequest(new { 
                    message = $"Offer already given for coupon '{coupon.Code}'. It remains valid until it expires on {coupon.ExpiryDate:dd MMM yyyy}." 
                });
            }

            int count = await _notificationService.BroadcastCouponNotificationAsync(coupon);
            return Ok(new { message = $"Notification broadcasted to {count} customer(s) successfully.", sentCount = count });
        }

        [HttpPost("{id}/notify-user/{userId}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> SendCouponToUser(int id, string userId)
        {
            var coupon = await _couponService.GetCouponByIdAsync(id);
            if (coupon == null || !coupon.IsActive)
            {
                return NotFound(new { message = "Active coupon not found." });
            }

            if (coupon.ExpiryDate < DateTime.UtcNow)
            {
                return BadRequest(new { message = $"Coupon '{coupon.Code}' has expired and cannot be sent." });
            }

            bool alreadySent = await _notificationService.HasCouponOfferBeenSentToUserAsync(userId, coupon);
            if (alreadySent)
            {
                return BadRequest(new { 
                    message = $"Offer already given to this user for coupon '{coupon.Code}'. It remains valid until it expires on {coupon.ExpiryDate:dd MMM yyyy}." 
                });
            }

            var notification = await _notificationService.SendCouponToUserAsync(userId, coupon);
            if (notification == null)
            {
                return BadRequest(new { 
                    message = $"Offer already given to this user for coupon '{coupon.Code}'. It remains valid until it expires on {coupon.ExpiryDate:dd MMM yyyy}." 
                });
            }

            return Ok(new { message = $"Exclusive coupon notification sent to user successfully.", notification });
        }

        [HttpDelete("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteCoupon(int id)
        {
            var success = await _couponService.DeleteCouponAsync(id);
            if (!success)
            {
                return NotFound(new { message = "Coupon not found." });
            }
            return Ok(new { message = "Coupon deactivated successfully." });
        }
    }
}
