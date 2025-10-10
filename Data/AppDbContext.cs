using Backend.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace DoctorPatientSystem.Data
{
    public class AppDbContext : IdentityDbContext<ApplicationUser>
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        public DbSet<Doctor> Doctors { get; set; }
        public DbSet<Patient> Patients { get; set; }
        public DbSet<ClinicHour> ClinicHours { get; set; }
        public DbSet<Booking> Bookings { get; set; }
        public DbSet<Payment> Payments { get; set; }
        public DbSet<DoctorVacation> DoctorVacations { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            // ApplicationUser indexes
            builder.Entity<ApplicationUser>()
                .HasIndex(u => u.Email)
                .IsUnique(true);

            // Patient <-> ApplicationUser (1:1)
            builder.Entity<Patient>()
                .HasOne(p => p.User)
                .WithOne()
                .HasForeignKey<Patient>(p => p.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            // Doctor <-> ApplicationUser (1:1)
            builder.Entity<Doctor>()
                .HasOne(d => d.User)
                .WithOne()
                .HasForeignKey<Doctor>(d => d.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            // Doctor - ClinicHour (1 - many)
            builder.Entity<ClinicHour>()
                .HasOne(c => c.Doctor)
                .WithMany(d => d.ClinicHours)
                .HasForeignKey(c => c.DoctorId)
                .OnDelete(DeleteBehavior.Cascade);

            // Doctor - Booking (1 - many)
            builder.Entity<Booking>()
                .HasOne(b => b.Doctor)
                .WithMany(d => d.Bookings)
                .HasForeignKey(b => b.DoctorId)
                .OnDelete(DeleteBehavior.Restrict);

            // Patient - Booking (1 - many)
            builder.Entity<Booking>()
                .HasOne(b => b.Patient)
                .WithMany(p => p.Bookings)
                .HasForeignKey(b => b.PatientId)
                .OnDelete(DeleteBehavior.Restrict);

            // Booking - Payment (1 - 0..1)
            builder.Entity<Payment>()
                   .HasOne(p => p.Booking)
                   .WithOne(b => b.Payment)
                   .HasForeignKey<Payment>(p => p.BookingId)
                   .IsRequired(false)
                   .OnDelete(DeleteBehavior.SetNull);

            // Doctor - Vacation (1 - many) 
            builder.Entity<DoctorVacation>()
                .HasOne(v => v.Doctor)
                .WithMany(d => d.Vacations)
                .HasForeignKey(v => v.DoctorId)
                .OnDelete(DeleteBehavior.Cascade);

            // Unique index for patient phone
            builder.Entity<Patient>()
                .HasIndex(p => new { p.CountryCode, p.PhoneNumber })
                .IsUnique(true);

            // Check constraints (EF Core 5.0+)
            builder.Entity<ClinicHour>()
                .ToTable(t => t.HasCheckConstraint("CK_ClinicHour_StartBeforeEnd", "[StartTime] < [EndTime]"));

            builder.Entity<Booking>()
                .ToTable(t => t.HasCheckConstraint("CK_Booking_StartBeforeEnd", "[StartDateTime] < [EndDateTime]"));

            builder.Entity<DoctorVacation>()
                .ToTable(t => t.HasCheckConstraint("CK_DoctorVacation_StartBeforeEnd", "[StartDate] < [EndDate]"));

            // Limits
            builder.Entity<Doctor>().Property(d => d.ClinicAddress).HasMaxLength(500);
            builder.Entity<Doctor>().Property(d => d.Specialization).HasMaxLength(200);
            builder.Entity<Doctor>().Property(d => d.Qualification).HasMaxLength(200);
        }
    }
}