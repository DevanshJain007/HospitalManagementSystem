using System.ComponentModel.DataAnnotations;

namespace Backend.Models
{
    public class Doctor
    {
        public int Id { get; set; }

        [Required]
        public string UserId { get; set; } //ForignKey(FK) -> ApplicationUser.Id basically it store the value of this nothing much 
        public ApplicationUser User { get; set; } //This tells User to automatically load the full ApplicationUser and Instead of manually joining tables, you can access user info directly in C# code:var booking = db.Bookings.Include(b => b.User).FirstOrDefault();  Console.WriteLine(booking.User.FullName);
        

        [MaxLength(200)]
        public string Specialization { get; set; }

        [MaxLength(200)]
        public string Qualification { get; set; }

        [MaxLength(500)]
        public string ClinicAddress { get; set; }

        public int SlotDurationMinutes { get; set; } = 60; //1hour 
        public TimeSpan ClinicStartTime {  get; set; }= TimeSpan.FromHours(10);  // if he dont select default starting time is 10
        public TimeSpan ClinicEndTime { get; set; } = TimeSpan.FromHours(18); //similarly end time is 6
        public int MaxAdvanceDays { get; set; } = 60; //two months advance days

        public ICollection<DoctorVacation> Vacations { get; set; }   //New
        public ICollection<ClinicHour> ClinicHours { get; set; }
        public ICollection<Booking> Bookings { get; set; }
    }
}
