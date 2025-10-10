using Backend.DTOs;

namespace Backend.Services
{
    public interface IPaymentService
    {
        Task<PaymentIntentDto> CreatePaymentIntentAsync(CreatePaymentDto dto);
        Task<PaymentDto> ConfirmPaymentAsync(ConfirmPaymentDto dto);
        Task<RefundResponseDto> RefundPaymentAsync(RefundPaymentDto dto);
        Task<PaymentDto> GetPaymentByIdAsync(int paymentId);
        Task<List<PaymentDto>> GetPaymentsByBookingIdAsync(int bookingId);
    }
}

