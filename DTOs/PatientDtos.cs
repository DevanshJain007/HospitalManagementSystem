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
        [Required]
        public string FirstName { get; set; }
        
        [Required]
        public string LastName { get; set; }
        
        [Required]
        public DateTime DateOfBirth { get; set; }
        
        [Required]
        [RegularExpression(@"^(Male|Female|Other)$", ErrorMessage = "Invalid gender")]
        public string Gender { get; set; }
        
        [Required]
        [RegularExpression(@"^\d{1,4}$", ErrorMessage = "Invalid country code")]
        public string CountryCode { get; set; }
        
        [Required]
        [RegularExpression(@"^\d{1,10}$", ErrorMessage = "Phone number must be up to 10 digits")]
        public string PhoneNumber { get; set; }
        
        public string IllnessHistory { get; set; }
        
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

