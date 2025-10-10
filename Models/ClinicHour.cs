using System.ComponentModel.DataAnnotations.Schema;

namespace Backend.Models
{
    public class ClinicHour
    {
        public int Id { get; set; }

        public int DoctorId { get; set; }
        public Doctor Doctor { get; set; }

        [Column(TypeName ="date")]
        public DateTime Date { get; set; }

        public TimeSpan StartTime { get; set; }
        public TimeSpan EndTime { get; set; }

        public bool IsHoliday { get; set; } = false;
        public string Notes { get; set; }

    }
}
