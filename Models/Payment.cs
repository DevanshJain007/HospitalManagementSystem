namespace Backend.Models
{
    


    public enum PaymentStatus
    {
        Created,
        Initiated,
        Paid,
        Refunded
    }
    public class Payment
    {
        public int Id { get; set; }

        public int? BookingId { get; set; }
        public Booking? Booking { get; set; }

        public decimal AmountInINR { get; set; }
        public string Currency { get; set; } = "INR";

        public string StripePaymentIntentId {  get; set; }

        public PaymentStatus Status { get; set; } = PaymentStatus.Initiated;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
       
    }
}
