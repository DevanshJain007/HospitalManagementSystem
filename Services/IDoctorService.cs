using Backend.DTOs;
using Backend.Models;

namespace Backend.Services
{
    public interface IDoctorService
    {
        // Profile Management
        Task<DoctorProfileDto> GetDoctorProfileAsync(int doctorId);
        Task<DoctorProfileDto> UpdateDoctorProfileAsync(int doctorId, UpdateDoctorProfileDto dto);

        // Vacation Management
        Task<DoctorVacationDto> CreateVacationAsync(int doctorId, CreateVacationDto dto);
        Task<List<DoctorVacationDto>> GetDoctorVacationsAsync(int doctorId);
        Task<DoctorVacationDto> UpdateVacationAsync(int doctorId, UpdateVacationDto dto);
        Task<bool> DeleteVacationAsync(int doctorId, int vacationId);

        // Default Clinic Hours Management
        Task<ClinicHoursUpdateResultDto> UpdateClinicHoursAsync(int doctorId, UpdateDoctorProfileDto dto, bool cancelConflictingBookings);
        Task<List<BookingDto>> GetConflictingBookingsAsync(int doctorId, TimeSpan newStartTime, TimeSpan newEndTime);

        // Date-Specific Clinic Hours Management
        Task<ClinicHourDto> CreateDateSpecificHoursAsync(int doctorId, CreateClinicHourDto dto, bool cancelConflictingBookings);
        Task<List<ClinicHourDto>> GetDateSpecificHoursAsync(int doctorId);
        Task<ClinicHourDto> GetClinicHoursForDateAsync(int doctorId, DateTime date);
        Task<bool> DeleteDateSpecificHoursAsync(int doctorId, int clinicHourId);
        Task<List<BookingDto>> GetConflictingBookingsForDateAsync(int doctorId, DateTime date, TimeSpan startTime, TimeSpan endTime);
    }
}

