using Ecom.DTOs.Payment;

namespace Ecom.Services
{
    public interface IPaymentService
    {
        Task<PaymentResponseDto> InitializePayment(int userId, InitializePaymentDto dto);
        Task<PaymentVerificationResponseDto> VerifyPayment(string reference);
    }
}