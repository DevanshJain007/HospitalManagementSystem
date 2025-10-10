namespace Backend.Models
{
    public class DoctorVacation
    {
        public int Id { get; set; }

        // FK to Doctor
        public int DoctorId { get; set; }
        public Doctor Doctor { get; set; }

        // Range of leave
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }

        // Optional: reason for leave
        public string Reason { get; set; }

        // Status (in case doctor wants to cancel/edit leave)
        public bool IsActive { get; set; } = true;
    }
}
