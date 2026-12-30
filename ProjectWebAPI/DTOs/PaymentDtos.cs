namespace ProjectWebAPI.DTOs
{
    public class PaymentCreateOrderDto
    {
        public int OrderId { get; set; }
    }

    public class PaymentVerifyDto
    {
        public string RazorpayOrderId { get; set; } = string.Empty;
        public string RazorpayPaymentId { get; set; } = string.Empty;
        public string RazorpaySignature { get; set; } = string.Empty;
    }

    public class RazorpayOrderResponseDto
    {
        public string RazorpayOrderId { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public string Currency { get; set; } = "INR";
        public string KeyId { get; set; } = string.Empty;
        public int OrderId { get; set; }
    }
}
