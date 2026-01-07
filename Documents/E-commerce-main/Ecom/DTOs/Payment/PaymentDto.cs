namespace Ecom.DTOs.Payment
{
    public class InitializePaymentDto
    {
        public decimal Amount { get; set; }
        public string Email { get; set; }
        public string? CallbackUrl { get; set; }
    }

    public class PaymentResponseDto
    {
        public bool Status { get; set; }
        public string Message { get; set; }
        public string AuthorizationUrl { get; set; }
        public string AccessCode { get; set; }
        public string Reference { get; set; }
    }

    public class VerifyPaymentDto
    {
        public string Reference { get; set; }
    }

    public class PaymentVerificationResponseDto
    {
        public bool Status { get; set; }
        public string Message { get; set; }
        public decimal Amount { get; set; }
        public string Reference { get; set; }
        public string PaymentStatus { get; set; }
    }
}