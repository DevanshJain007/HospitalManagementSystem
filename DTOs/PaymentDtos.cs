using System.ComponentModel.DataAnnotations;
using Backend.Models;

namespace Backend.DTOs
{
    public class PaymentDto
    {
        public int Id { get; set; }
        public int? BookingId { get; set; }
        public decimal AmountInINR { get; set; }
        public string Currency { get; set; }
        public string StripePaymentIntentId { get; set; }
        public PaymentStatus Status { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class CreatePaymentDto
    {
        [Required]
        public int BookingId { get; set; }
        
        [Required]
        [Range(1, 10000)]
        public decimal AmountInINR { get; set; }
    }

    public class PaymentIntentDto
    {
        public string ClientSecret { get; set; }
        public string PaymentIntentId { get; set; }
        public decimal Amount { get; set; }
        public string Currency { get; set; }
    }

    public class ConfirmPaymentDto
    {
        [Required]
        public string PaymentIntentId { get; set; }
        
        [Required]
        public int BookingId { get; set; }
    }

    public class RefundPaymentDto
    {
        [Required]
        public int PaymentId { get; set; }
        
        public string? Reason { get; set; }
    }

    public class RefundResponseDto
    {
        public bool Success { get; set; }
        public string RefundId { get; set; }
        public decimal Amount { get; set; }
        public string Status { get; set; }
        public string Message { get; set; }
    }
}

