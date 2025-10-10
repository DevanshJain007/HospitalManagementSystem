using System;
using System.Threading.Tasks;
using Backend.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.EntityFrameworkCore;

namespace DoctorPatientSystem.Data
{
    public static class SeedData
    {
        public static async Task EnsureSeededAsync(IServiceProvider services)
        {
            using var scope = services.CreateScope();
            var provider = scope.ServiceProvider;

            var userManager = provider.GetRequiredService<UserManager<ApplicationUser>>();
            var roleManager = provider.GetRequiredService<RoleManager<IdentityRole>>();
            var db = provider.GetRequiredService<AppDbContext>();

            const string doctorRole = "Doctor";
            const string patientRole = "Patient";
            const string doctorEmail = "doctor@demo.com";
            const string doctorPassword = "123456"; // demo only - change in prod
            const string patientEmail = "patient@demo.com";
            const string patientPassword = "123456"; // demo only - change in prod

            // Ensure roles exist
            if (!await roleManager.RoleExistsAsync(doctorRole))
                await roleManager.CreateAsync(new IdentityRole(doctorRole));

            if (!await roleManager.RoleExistsAsync(patientRole))
                await roleManager.CreateAsync(new IdentityRole(patientRole));

            // Check if default doctor exists
            var existing = await userManager.FindByEmailAsync(doctorEmail);
            if (existing == null)
            {
                var doctorUser = new ApplicationUser
                {
                    UserName = doctorEmail,
                    Email = doctorEmail,
                    FullName = "Default Doctor"
                };

                var create = await userManager.CreateAsync(doctorUser, doctorPassword);
                if (create.Succeeded)
                {
                    await userManager.AddToRoleAsync(doctorUser, doctorRole);
                }
            }

            // Ensure doctor record exists for the doctor user
            var doctorUserFinal = await userManager.FindByEmailAsync(doctorEmail);
            if (doctorUserFinal != null)
            {
                var existingDoctor = await db.Doctors.FirstOrDefaultAsync(d => d.UserId == doctorUserFinal.Id);
                if (existingDoctor == null)
                {
                    var doc = new Doctor
                    {
                        UserId = doctorUserFinal.Id,
                        Specialization = "General",
                        Qualification = "MD",
                        ClinicStartTime = TimeSpan.FromHours(9),
                        ClinicEndTime = TimeSpan.FromHours(17),
                        ClinicAddress = "DeV Hospital For Coders"
                    };

                    db.Doctors.Add(doc);
                    await db.SaveChangesAsync();

                    // Seed DoctorVacation for this doctor
                    var vacation = new DoctorVacation
                    {
                        DoctorId = doc.Id,
                        StartDate = DateTime.Today.AddDays(5),
                        EndDate = DateTime.Today.AddDays(8),
                        Reason = "Conference Attendance",
                        IsActive = true
                    };

                    db.DoctorVacations.Add(vacation);
                    await db.SaveChangesAsync();

                    // Create sample bookings for testing
                    var sampleBookings = new[]
                    {
                        new Booking
                        {
                            PatientId = 1, // Assuming patient with ID 1 exists
                            DoctorId = doc.Id,
                            StartDateTime = DateTime.Now.AddDays(1).AddHours(10),
                            EndDateTime = DateTime.Now.AddDays(1).AddHours(11),
                            Status = BookingStatus.Pending,
                            Reason = "General consultation"
                        },
                        new Booking
                        {
                            PatientId = 1,
                            DoctorId = doc.Id,
                            StartDateTime = DateTime.Now.AddDays(2).AddHours(14),
                            EndDateTime = DateTime.Now.AddDays(2).AddHours(15),
                            Status = BookingStatus.Confirmed,
                            Reason = "Follow-up visit"
                        },
                        new Booking
                        {
                            PatientId = 1,
                            DoctorId = doc.Id,
                            StartDateTime = DateTime.Now.AddDays(-1).AddHours(9),
                            EndDateTime = DateTime.Now.AddDays(-1).AddHours(10),
                            Status = BookingStatus.Completed,
                            Reason = "Regular checkup"
                        }
                    };

                    db.Bookings.AddRange(sampleBookings);
                    await db.SaveChangesAsync();
                }
            }

            // Check if default patient exists
            var existingPatient = await userManager.FindByEmailAsync(patientEmail);
            if (existingPatient == null)
            {
                var patientUser = new ApplicationUser
                {
                    UserName = patientEmail,
                    Email = patientEmail,
                    FullName = "Demo Patient"
                };

                var createPatient = await userManager.CreateAsync(patientUser, patientPassword);
                if (createPatient.Succeeded)
                {
                    await userManager.AddToRoleAsync(patientUser, patientRole);
                }
            }

            // Ensure patient record exists for the patient user
            var patientUserFinal = await userManager.FindByEmailAsync(patientEmail);
            if (patientUserFinal != null)
            {
                var existingPatientRecord = await db.Patients.FirstOrDefaultAsync(p => p.UserId == patientUserFinal.Id);
                if (existingPatientRecord == null)
                {
                    var patient = new Patient
                    {
                        UserId = patientUserFinal.Id,
                        DateOfBirth = DateTime.Today.AddYears(-30),
                        Gender = "Male",
                        CountryCode = "1",
                        PhoneNumber = "1234567890",
                        IllnessHistory = "No significant medical history",
                        PhotoUrl = "/uploads/default-patient.png"
                    };

                    db.Patients.Add(patient);
                    await db.SaveChangesAsync();
                }
            }

            // Check for existing users who might be doctors but don't have doctor records
            var allUsers = await userManager.Users.ToListAsync();
            foreach (var user in allUsers)
            {
                var isDoctor = await userManager.IsInRoleAsync(user, doctorRole);
                if (isDoctor)
                {
                    var existingDoctorRecord = await db.Doctors.FirstOrDefaultAsync(d => d.UserId == user.Id);
                    if (existingDoctorRecord == null)
                    {
                        var doc = new Doctor
                        {
                            UserId = user.Id,
                            Specialization = "General",
                            Qualification = "MD",
                            ClinicStartTime = TimeSpan.FromHours(9),
                            ClinicEndTime = TimeSpan.FromHours(17),
                            ClinicAddress = "DeV Hospital For Coders"
                        };

                        db.Doctors.Add(doc);
                        await db.SaveChangesAsync();
                    }
                }
            }
        }
    }
}
// answer of question :So the rule is:

//If you only use FK properties (DoctorId), you need to SaveChanges() first to get the real Id.

//If you use navigation properties (Doctor.Vacations.Add(...)), you can save everything in one transaction.

//The first save ensures the Doctor record actually gets an Id from the database (since Doctor.Id is usually auto-generated identity/PK).

//You need that Id immediately to link it to DoctorVacation.DoctorId.

//If you didn’t call SaveChangesAsync() before creating DoctorVacation, then doc.Id would still be 0 (default for int) until EF sends the insert SQL to the database.