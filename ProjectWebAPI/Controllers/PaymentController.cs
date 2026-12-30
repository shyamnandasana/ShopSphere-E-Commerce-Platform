using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProjectWebAPI.DTOs;
using ProjectWebAPI.Services;

namespace ProjectWebAPI.Controllers
{
    [ApiController]
    [Route("api/payment")]
    [Authorize]
    public class PaymentController : ControllerBase
    {
        private readonly PaymentService _paymentService;

        public PaymentController(PaymentService paymentService)
        {
            _paymentService = paymentService;
        }

        [HttpPost("create-order")]
        [Authorize(Roles = "Customer")]
        public async Task<IActionResult> CreateOrder([FromBody] PaymentCreateOrderDto dto)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId)) return Unauthorized();

            var razorpayOrder = await _paymentService.CreateRazorpayOrderAsync(dto.OrderId, userId);
            if (razorpayOrder == null)
            {
                return BadRequest(new { message = "Could not initiate payment. Order not found or mismatch." });
            }

            return Ok(razorpayOrder);
        }

        [HttpPost("verify")]
        [Authorize(Roles = "Customer")]
        public async Task<IActionResult> VerifyPayment([FromBody] PaymentVerifyDto dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId)) return Unauthorized();

            var verified = await _paymentService.VerifyPaymentSignatureAsync(dto, userId);
            if (!verified)
            {
                return BadRequest(new { message = "Payment signature verification failed. Payment marked as Failed." });
            }

            return Ok(new { message = "Payment verified and order captured successfully!" });
        }

        [HttpPost("refund/{returnId}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> RefundOrder(int returnId, [FromBody] string adminNote)
        {
            var success = await _paymentService.ProcessRefundAsync(returnId, adminNote);
            if (!success)
            {
                return BadRequest(new { message = "Could not process refund. Ensure the return is Approved and paid." });
            }

            return Ok(new { message = "Refund processed successfully." });
        }
    }
}
