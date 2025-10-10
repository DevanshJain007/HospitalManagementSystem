using Backend.DTOs;
using Backend.Models;
using DoctorPatientSystem.Data;
using Microsoft.EntityFrameworkCore;
using Stripe;

namespace Backend.Services
{
    public class PaymentService : IPaymentService
    {
        private readonly AppDbContext _context;
        private readonly ILogger<PaymentService> _logger;
        private readonly IConfiguration _configuration;

        public PaymentService(
            AppDbContext context, 
            ILogger<PaymentService> logger,
            IConfiguration configuration)
        {
            _context = context;
            _logger = logger;
            _configuration = configuration;

            // Initialize Stripe
            StripeConfiguration.ApiKey = _configuration["Stripe:SecretKey"];
        }

        public async Task<PaymentIntentDto> CreatePaymentIntentAsync(CreatePaymentDto dto)
        {
            try
            {
                // Verify booking exists and is pending
                var booking = await _context.Bookings
                    .Include(b => b.Patient)
                    .ThenInclude(p => p.User)
                    .FirstOrDefaultAsync(b => b.Id == dto.BookingId);

                if (booking == null)
                    throw new ArgumentException("Booking not found");

                if (booking.Status != BookingStatus.Pending)
                    throw new InvalidOperationException("Booking is not in pending status");

                // Check if payment already exists
                var existingPayment = await _context.Payments
                    .FirstOrDefaultAsync(p => p.BookingId == dto.BookingId);

                if (existingPayment != null)
                {
                    if (existingPayment.Status == PaymentStatus.Paid)
                        throw new InvalidOperationException("Payment already completed");

                    // Return existing payment intent
                    return new PaymentIntentDto
                    {
                        ClientSecret = await GetPaymentIntentClientSecretAsync(existingPayment.StripePaymentIntentId),
                        PaymentIntentId = existingPayment.StripePaymentIntentId,
                        Amount = existingPayment.AmountInINR,
                        Currency = existingPayment.Currency
                    };
                }

                // Create Stripe Payment Intent
                var options = new PaymentIntentCreateOptions
                {
                    Amount = (long)(dto.AmountInINR * 100), // Convert to paise
                    Currency = "inr",
                    PaymentMethodTypes = new List<string> { "card" },
                    Metadata = new Dictionary<string, string>
                    {
                        { "booking_id", dto.BookingId.ToString() },
                        { "patient_id", booking.PatientId.ToString() }
                    }
                };

                var service = new PaymentIntentService();
                var paymentIntent = await service.CreateAsync(options);

                // Create payment record
                var payment = new Payment
                {
                    BookingId = dto.BookingId,
                    AmountInINR = dto.AmountInINR,
                    Currency = "INR",
                    StripePaymentIntentId = paymentIntent.Id,
                    Status = PaymentStatus.Initiated
                };

                _context.Payments.Add(payment);
                await _context.SaveChangesAsync();

                return new PaymentIntentDto
                {
                    ClientSecret = paymentIntent.ClientSecret,
                    PaymentIntentId = paymentIntent.Id,
                    Amount = dto.AmountInINR,
                    Currency = "INR"
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating payment intent for booking {BookingId}", dto.BookingId);
                throw;
            }
        }

        public async Task<PaymentDto> ConfirmPaymentAsync(ConfirmPaymentDto dto)
        {
            try
            {
                var payment = await _context.Payments
                    .Include(p => p.Booking)
                    .FirstOrDefaultAsync(p => p.StripePaymentIntentId == dto.PaymentIntentId && p.BookingId == dto.BookingId);

                if (payment == null)
                    throw new ArgumentException("Payment not found");

                // Verify payment with Stripe
                var service = new PaymentIntentService();
                var paymentIntent = await service.GetAsync(dto.PaymentIntentId);

                if (paymentIntent.Status != "succeeded")
                    throw new InvalidOperationException("Payment not successful");

                // Update payment status
                payment.Status = PaymentStatus.Paid;
                await _context.SaveChangesAsync();

                // Update booking status to confirmed
                payment.Booking.Status = BookingStatus.Confirmed;
                await _context.SaveChangesAsync();

                return new PaymentDto
                {
                    Id = payment.Id,
                    BookingId = payment.BookingId,
                    AmountInINR = payment.AmountInINR,
                    Currency = payment.Currency,
                    StripePaymentIntentId = payment.StripePaymentIntentId,
                    Status = payment.Status,
                    CreatedAt = payment.CreatedAt
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error confirming payment {PaymentIntentId}", dto.PaymentIntentId);
                throw;
            }
        }

        public async Task<RefundResponseDto> RefundPaymentAsync(RefundPaymentDto dto)
        {
            try
            {
                var payment = await _context.Payments
                    .FirstOrDefaultAsync(p => p.Id == dto.PaymentId);

                if (payment == null)
                    throw new ArgumentException("Payment not found");

                if (payment.Status != PaymentStatus.Paid)
                    throw new InvalidOperationException("Payment is not completed");

                // Create Stripe refund
                var options = new RefundCreateOptions
                {
                    PaymentIntent = payment.StripePaymentIntentId,
                    Amount = (long)(payment.AmountInINR * 100), // Convert to paise
                    Reason = dto.Reason ?? "Booking cancelled"
                };

                var service = new RefundService();
                var refund = await service.CreateAsync(options);

                // Update payment status
                payment.Status = PaymentStatus.Refunded;
                await _context.SaveChangesAsync();

                return new RefundResponseDto
                {
                    Success = true,
                    RefundId = refund.Id,
                    Amount = payment.AmountInINR,
                    Status = refund.Status,
                    Message = "Refund processed successfully"
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error refunding payment {PaymentId}", dto.PaymentId);
                return new RefundResponseDto
                {
                    Success = false,
                    RefundId = "",
                    Amount = 0,
                    Status = "failed",
                    Message = ex.Message
                };
            }
        }

        public async Task<PaymentDto> GetPaymentByIdAsync(int paymentId)
        {
            var payment = await _context.Payments
                .FirstOrDefaultAsync(p => p.Id == paymentId);

            if (payment == null)
                throw new ArgumentException("Payment not found");

            return new PaymentDto
            {
                Id = payment.Id,
                BookingId = payment.BookingId,
                AmountInINR = payment.AmountInINR,
                Currency = payment.Currency,
                StripePaymentIntentId = payment.StripePaymentIntentId,
                Status = payment.Status,
                CreatedAt = payment.CreatedAt
            };
        }

        public async Task<List<PaymentDto>> GetPaymentsByBookingIdAsync(int bookingId)
        {
            var payments = await _context.Payments
                .Where(p => p.BookingId == bookingId)
                .ToListAsync();

            return payments.Select(p => new PaymentDto
            {
                Id = p.Id,
                BookingId = p.BookingId,
                AmountInINR = p.AmountInINR,
                Currency = p.Currency,
                StripePaymentIntentId = p.StripePaymentIntentId,
                Status = p.Status,
                CreatedAt = p.CreatedAt
            }).ToList();
        }

        private async Task<string> GetPaymentIntentClientSecretAsync(string paymentIntentId)
        {
            var service = new PaymentIntentService();
            var paymentIntent = await service.GetAsync(paymentIntentId);
            return paymentIntent.ClientSecret;
        }
    }
}

