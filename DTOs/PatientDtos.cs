using System.ComponentModel.DataAnnotations;

namespace Backend.DTOs
{
    public class PatientListDto
    {
        public int Id { get; set; }
        public string FullName { get; set; }
        public string Email { get; set; }
        public string PhoneNumber { get; set; }
        public string CountryCode { get; set; }
        public DateTime DateOfBirth { get; set; }
        public string Gender { get; set; }
        public bool IsBlocked { get; set; }
        public DateTime CreatedAt { get; set; }
        public string PhotoUrl { get; set; }
    }

    public class PatientDetailDto
    {
        public int Id { get; set; }
        public string FullName { get; set; }
        public string FirstName { get; set; }
        public string LastName { get; set; }
        public string Email { get; set; }
        public string PhoneNumber { get; set; }
        public string CountryCode { get; set; }
        public DateTime DateOfBirth { get; set; }
        public string Gender { get; set; }
        public string IllnessHistory { get; set; }
        public string PhotoUrl { get; set; }
        public bool IsBlocked { get; set; }
        public DateTime CreatedAt { get; set; }
        public List<BookingDto> Bookings { get; set; } = new();
    }

    public class UpdatePatientDto
    {
        public string? FirstName { get; set; }
        
        public string? LastName { get; set; }
        
        public string? IllnessHistory { get; set; }
        
        public IFormFile? Picture { get; set; }
    }

    public class BlockPatientDto
    {
        [Required]
        public int PatientId { get; set; }
        
        [Required]
        public bool IsBlocked { get; set; }
    }
}

