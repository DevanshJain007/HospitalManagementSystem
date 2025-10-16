using System.ComponentModel.DataAnnotations;

namespace Backend.DTOs
{
    public class DoctorProfileDto
    {
        public int Id { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Specialization { get; set; } = string.Empty;
        public string Qualification { get; set; } = string.Empty;
        public string ClinicAddress { get; set; } = string.Empty;
        public TimeSpan ClinicStartTime { get; set; }
        public TimeSpan ClinicEndTime { get; set; }
        public int SlotDurationMinutes { get; set; }
        public int MaxAdvanceDays { get; set; }
    }

    public class UpdateDoctorProfileDto
    {
        [MaxLength(200)]
        public string? Specialization { get; set; }
        
        [MaxLength(200)]
        public string? Qualification { get; set; }
        
        [MaxLength(500)]
        public string? ClinicAddress { get; set; }
        
        public TimeSpan? ClinicStartTime { get; set; }
        
        public TimeSpan? ClinicEndTime { get; set; }
        
        [Range(30, 120)]
        public int? SlotDurationMinutes { get; set; }
        
        [Range(1, 90)]
        public int? MaxAdvanceDays { get; set; }
    }

    public class ClinicHourDto
    {
        public int Id { get; set; }
        public DateTime Date { get; set; }
        public TimeSpan StartTime { get; set; }
        public TimeSpan EndTime { get; set; }
        public bool IsHoliday { get; set; }
        public string? Notes { get; set; }
    }

    public class CreateClinicHourDto
    {
        [Required]
        public DateTime Date { get; set; }
        
        [Required]
        public TimeSpan StartTime { get; set; }
        
        [Required]
        public TimeSpan EndTime { get; set; }
        
        public bool IsHoliday { get; set; } = false;
        
        public string? Notes { get; set; }
    }

    public class DoctorVacationDto
    {
        public int Id { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public string? Reason { get; set; }
        public bool IsActive { get; set; }
    }

    public class CreateVacationDto
    {
        [Required]
        public DateTime StartDate { get; set; }
        
        [Required]
        public DateTime EndDate { get; set; }
        
        public string? Reason { get; set; }
    }

    public class UpdateVacationDto
    {
        [Required]
        public int VacationId { get; set; }
        
        [Required]
        public DateTime StartDate { get; set; }
        
        [Required]
        public DateTime EndDate { get; set; }
        
        public string? Reason { get; set; }
        
        [Required]
        public bool IsActive { get; set; }
    }

    public class ClinicHoursUpdateResultDto
    {
        public bool HasConflicts { get; set; }
        public List<BookingDto> ConflictingBookings { get; set; } = new List<BookingDto>();
        public string Message { get; set; } = string.Empty;
    }
}

