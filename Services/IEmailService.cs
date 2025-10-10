using Backend.Models;

namespace Backend.Services
{
    public interface IEmailService
    {
        Task SendBookingConfirmationEmailAsync(Booking booking);
        Task SendBookingCancellationEmailAsync(Booking booking);
        Task SendBookingRejectionEmailAsync(Booking booking);
        Task SendBookingCompletionEmailAsync(Booking booking);
        Task SendPaymentConfirmationEmailAsync(Booking booking);
        Task SendRefundConfirmationEmailAsync(Booking booking);
    }
}

