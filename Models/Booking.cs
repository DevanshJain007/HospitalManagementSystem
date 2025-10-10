namespace Backend.Models
{
    public enum BookingStatus
    {
        Pending,
        Confirmed,
        Rejected,
        Cancelled,
        Completed
    }
    public class Booking
    {
        //
        public int Id { get; set; }

        public int PatientId { get; set; }
        public Patient Patient { get; set; }

        public int DoctorId { get; set; }
        public Doctor Doctor { get; set; }

        public DateTime StartDateTime { get; set; }
        public DateTime EndDateTime { get; set; }

        public BookingStatus Status { get; set; } = BookingStatus.Pending;
        public string Reason { get; set; }
        public DateTime CreatedDateTime { get; set; } = DateTime.Now;

        public Payment? Payment { get; set; }

    }
}
