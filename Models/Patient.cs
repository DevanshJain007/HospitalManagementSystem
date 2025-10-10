using System.ComponentModel.DataAnnotations;

namespace Backend.Models
{
    public class Patient
    {
        public int Id { get; set; }

        [Required]
        public string UserId { get; set; }//fk
        public ApplicationUser User { get; set; }

        [Required]
        public DateTime DateOfBirth  { get; set; }

        [Required,MaxLength(10)]
        public string Gender { get; set; }

        [Required,MaxLength(8)]
        public string CountryCode { get; set; }
        [Required , MaxLength(10)]
        public string PhoneNumber { get; set; }

        public string IllnessHistory { get; set; }

        public string PhotoUrl { get; set; }

        public ICollection<Booking> Bookings { get; set; }



    }
}
