using System.ComponentModel.DataAnnotations;
using Backend.Models;

namespace Backend.DTOs
{
    public class BookingDto
    {
        public int Id { get; set; }
        public int PatientId { get; set; }
        public string PatientName { get; set; }
        public string PatientEmail { get; set; }
        public string PatientPhone { get; set; }
        public string PatientPhotoUrl { get; set; }
        public string PatientIllnessHistory { get; set; }
        public DateTime StartDateTime { get; set; }
        public DateTime EndDateTime { get; set; }
        public BookingStatus Status { get; set; }
        public string Reason { get; set; }
        public DateTime CreatedDateTime { get; set; }
        public decimal? PaymentAmount { get; set; }
        public string? PaymentStatus { get; set; }
    }

    public class CreateBookingDto
    {
        [Required]
        public string Reason { get; set; }
        
        [Required]
        public DateTime StartDateTime { get; set; }
        
        [Required]
        public DateTime EndDateTime { get; set; }
    }

    public class UpdateBookingDto
    {
        [Required]
        public string Reason { get; set; }
        
        [Required]
        public DateTime StartDateTime { get; set; }
        
        [Required]
        public DateTime EndDateTime { get; set; }
    }

    public class BookingStatusDto
    {
        [Required]
        public int BookingId { get; set; }
        
        [Required]
        public BookingStatus Status { get; set; }
    }

    public class BookingCalendarDto
    {
        public int Id { get; set; }
        public string Title { get; set; }
        public DateTime Start { get; set; }
        public DateTime End { get; set; }
        public string Color { get; set; }
        public string Status { get; set; }
        public string PatientName { get; set; }
        public string PatientPhotoUrl { get; set; }
        public string Reason { get; set; }
    }

    public class BookingFilterDto
    {
        public string Filter { get; set; } = "all"; // all, upcoming, completed
        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }
    }

    public class RevisitBookingDto
    {
        [Required]
        public int OriginalBookingId { get; set; }
        
        [Required]
        public DateTime StartDateTime { get; set; }
        
        [Required]
        public DateTime EndDateTime { get; set; }
        
        public string Reason { get; set; }
    }
}

