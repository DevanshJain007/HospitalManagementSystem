using Backend.DTOs;
using Backend.Models;
using DoctorPatientSystem.Data;
using Microsoft.EntityFrameworkCore;


namespace Backend.Services
{
    public class DoctorService : IDoctorService
    {
        private readonly AppDbContext _context;
        private readonly ILogger<DoctorService> _logger;

        public DoctorService(AppDbContext context, ILogger<DoctorService> logger)
        {
            _context = context;
            _logger = logger;
        }

        // Get doctor profile with clinic settings
        public async Task<DoctorProfileDto> GetDoctorProfileAsync(int doctorId)
        {
            var doctor = await _context.Doctors
                .Include(d => d.User)
                .FirstOrDefaultAsync(d => d.Id == doctorId);

            if (doctor == null)
                throw new ArgumentException("Doctor not found");

            return new DoctorProfileDto
            {
                Id = doctor.Id,
                FullName = doctor.User?.FullName ?? string.Empty,
                Email = doctor.User?.Email ?? string.Empty,
                Specialization = doctor.Specialization ?? string.Empty,
                Qualification = doctor.Qualification ?? string.Empty,
                ClinicAddress = doctor.ClinicAddress ?? string.Empty,
                ClinicStartTime = doctor.ClinicStartTime,
                ClinicEndTime = doctor.ClinicEndTime,
                SlotDurationMinutes = doctor.SlotDurationMinutes,
                MaxAdvanceDays = doctor.MaxAdvanceDays
            };
        }

        // Update doctor profile (simple update without clinic hours conflict checking)
        public async Task<DoctorProfileDto> UpdateDoctorProfileAsync(int doctorId, UpdateDoctorProfileDto dto)
        {
            var doctor = await _context.Doctors
                .Include(d => d.User)
                .FirstOrDefaultAsync(d => d.Id == doctorId);

            if (doctor == null)
                throw new ArgumentException("Doctor not found");

            if (!string.IsNullOrEmpty(dto.Specialization)) doctor.Specialization = dto.Specialization;
            if (!string.IsNullOrEmpty(dto.Qualification)) doctor.Qualification = dto.Qualification;
            if (!string.IsNullOrEmpty(dto.ClinicAddress)) doctor.ClinicAddress = dto.ClinicAddress;
            if (dto.SlotDurationMinutes.HasValue) doctor.SlotDurationMinutes = dto.SlotDurationMinutes.Value;
            if (dto.MaxAdvanceDays.HasValue) doctor.MaxAdvanceDays = dto.MaxAdvanceDays.Value;

            // Only update times if they are provided and different
            if (dto.ClinicStartTime.HasValue) doctor.ClinicStartTime = dto.ClinicStartTime.Value;
            if (dto.ClinicEndTime.HasValue) doctor.ClinicEndTime = dto.ClinicEndTime.Value;

            await _context.SaveChangesAsync();

            return await GetDoctorProfileAsync(doctorId);
        }

        // Update clinic hours with conflict checking
        // This checks if any upcoming bookings fall outside the new clinic hours
        public async Task<ClinicHoursUpdateResultDto> UpdateClinicHoursAsync(
            int doctorId, 
            UpdateDoctorProfileDto dto, 
            bool cancelConflictingBookings)
        {
            var doctor = await _context.Doctors.FirstOrDefaultAsync(d => d.Id == doctorId);
            if (doctor == null)
                throw new ArgumentException("Doctor not found");

            // Get new times or use existing ones
            var newStartTime = dto.ClinicStartTime ?? doctor.ClinicStartTime;
            var newEndTime = dto.ClinicEndTime ?? doctor.ClinicEndTime;

            // Validate: End time must be after start time
            if (newEndTime <= newStartTime)
                throw new InvalidOperationException("End time must be after start time");

            // Get all upcoming bookings that might conflict
            var conflictingBookings = await GetConflictingBookingsAsync(doctorId, newStartTime, newEndTime);

            var result = new ClinicHoursUpdateResultDto
            {
                HasConflicts = conflictingBookings.Count > 0,
                ConflictingBookings = conflictingBookings
            };

            // If there are conflicts and user wants to cancel them
            if (result.HasConflicts && cancelConflictingBookings)
            {
                // Cancel all conflicting bookings
                var bookingIds = conflictingBookings.Select(b => b.Id).ToList();
                var bookingsToCancel = await _context.Bookings
                    .Where(b => bookingIds.Contains(b.Id))
                    .ToListAsync();

                foreach (var booking in bookingsToCancel)
                {
                    booking.Status = BookingStatus.Cancelled;
                }

                result.Message = $"Clinic hours updated. {bookingsToCancel.Count} bookings were cancelled.";
            }
            // If conflicts exist but user doesn't want to cancel
            else if (result.HasConflicts && !cancelConflictingBookings)
            {
                result.Message = "Cannot update clinic hours. Please cancel conflicting bookings first.";
                return result;
            }
            else
            {
                result.Message = "Clinic hours updated successfully.";
            }

            // Update the clinic hours
            doctor.ClinicStartTime = newStartTime;
            doctor.ClinicEndTime = newEndTime;
            
            if (dto.SlotDurationMinutes.HasValue)
                doctor.SlotDurationMinutes = dto.SlotDurationMinutes.Value;

            await _context.SaveChangesAsync();

            return result;
        }

        // Get all bookings that would fall outside new clinic hours
        // This helps doctor see which bookings will be affected before confirming
        public async Task<List<BookingDto>> GetConflictingBookingsAsync(
            int doctorId, 
            TimeSpan newStartTime, 
            TimeSpan newEndTime)
        {
            // Get all upcoming bookings (pending or confirmed)
            var upcomingBookings = await _context.Bookings
                .Include(b => b.Patient)
                .ThenInclude(p => p.User)
                .Include(b => b.Doctor)
                .Include(b => b.Payment)
                .Where(b => b.DoctorId == doctorId &&
                    b.StartDateTime > DateTime.Now &&
                    (b.Status == BookingStatus.Pending || b.Status == BookingStatus.Confirmed))
                .ToListAsync();

            // Filter bookings that fall outside new clinic hours
            var conflictingBookings = upcomingBookings
                .Where(b =>
                {
                    var bookingStartTime = b.StartDateTime.TimeOfDay;
                    var bookingEndTime = b.EndDateTime.TimeOfDay;

                    // Booking starts before new clinic opening time
                    // OR booking ends after new clinic closing time
                    return bookingStartTime < newStartTime || bookingEndTime > newEndTime;
                })
                .Select(MapBookingToDto)
                .ToList();

            return conflictingBookings;
        }

        // Create a vacation period
        // Validates that dates are in future and don't overlap with existing vacations
        public async Task<DoctorVacationDto> CreateVacationAsync(int doctorId, CreateVacationDto dto)
        {
            // Validate: Start date must be before end date
            if (dto.StartDate >= dto.EndDate)
                throw new InvalidOperationException("Start date must be before end date");

            // Validate: Cannot create vacation in the past
            if (dto.StartDate.Date < DateTime.Today)
                throw new InvalidOperationException("Cannot create vacation in the past");

            // Check for overlapping vacations
            var hasOverlap = await _context.DoctorVacations
                .AnyAsync(v => v.DoctorId == doctorId &&
                    v.IsActive &&
                    ((dto.StartDate >= v.StartDate && dto.StartDate < v.EndDate) ||
                     (dto.EndDate > v.StartDate && dto.EndDate <= v.EndDate) ||
                     (dto.StartDate <= v.StartDate && dto.EndDate >= v.EndDate)));

            if (hasOverlap)
                throw new InvalidOperationException("Vacation period overlaps with existing vacation");

            var vacation = new DoctorVacation
            {
                DoctorId = doctorId,
                StartDate = dto.StartDate.Date,
                EndDate = dto.EndDate.Date,
                Reason = dto.Reason ?? string.Empty,
                IsActive = true
            };

            _context.DoctorVacations.Add(vacation);
            await _context.SaveChangesAsync();

            return MapVacationToDto(vacation);
        }

        // Get all vacations for a doctor (both active and inactive)
        public async Task<List<DoctorVacationDto>> GetDoctorVacationsAsync(int doctorId)
        {
            var vacations = await _context.DoctorVacations
                .Where(v => v.DoctorId == doctorId)
                .OrderByDescending(v => v.StartDate)
                .ToListAsync();

            return vacations.Select(MapVacationToDto).ToList();
        }

        // Update vacation (change dates or mark as inactive)
        public async Task<DoctorVacationDto> UpdateVacationAsync(int doctorId, UpdateVacationDto dto)
        {
            var vacation = await _context.DoctorVacations
                .FirstOrDefaultAsync(v => v.Id == dto.VacationId && v.DoctorId == doctorId);

            if (vacation == null)
                throw new ArgumentException("Vacation not found");

            // Validate dates
            if (dto.StartDate >= dto.EndDate)
                throw new InvalidOperationException("Start date must be before end date");

            // Check for overlapping vacations (exclude current vacation)
            var hasOverlap = await _context.DoctorVacations
                .AnyAsync(v => v.DoctorId == doctorId &&
                    v.Id != vacation.Id &&
                    v.IsActive &&
                    ((dto.StartDate >= v.StartDate && dto.StartDate < v.EndDate) ||
                     (dto.EndDate > v.StartDate && dto.EndDate <= v.EndDate) ||
                     (dto.StartDate <= v.StartDate && dto.EndDate >= v.EndDate)));

            if (hasOverlap)
                throw new InvalidOperationException("Vacation period overlaps with existing vacation");

            vacation.StartDate = dto.StartDate.Date;
            vacation.EndDate = dto.EndDate.Date;
            vacation.Reason = dto.Reason ?? string.Empty;
            vacation.IsActive = dto.IsActive;

            await _context.SaveChangesAsync();

            return MapVacationToDto(vacation);
        }

        // Delete (or deactivate) a vacation
        public async Task<bool> DeleteVacationAsync(int doctorId, int vacationId)
        {
            var vacation = await _context.DoctorVacations
                .FirstOrDefaultAsync(v => v.Id == vacationId && v.DoctorId == doctorId);

            if (vacation == null)
                return false;

            // Check if there are any bookings during this vacation period
            var hasBookings = await _context.Bookings
                .AnyAsync(b => b.DoctorId == doctorId &&
                    b.StartDateTime.Date >= vacation.StartDate &&
                    b.StartDateTime.Date <= vacation.EndDate &&
                    (b.Status == BookingStatus.Pending || b.Status == BookingStatus.Confirmed));

            // If bookings exist, just mark as inactive (soft delete)
            // Otherwise, permanently delete
            if (hasBookings)
            {
                vacation.IsActive = false;
                await _context.SaveChangesAsync();
            }
            else
            {
                _context.DoctorVacations.Remove(vacation);
                await _context.SaveChangesAsync();
            }

            return true;
        }

        private DoctorVacationDto MapVacationToDto(DoctorVacation vacation)
        {
            return new DoctorVacationDto
            {
                Id = vacation.Id,
                StartDate = vacation.StartDate,
                EndDate = vacation.EndDate,
                Reason = vacation.Reason,
                IsActive = vacation.IsActive
            };
        }

        // Create date-specific clinic hours with conflict checking
        public async Task<ClinicHourDto> CreateDateSpecificHoursAsync(
            int doctorId, 
            CreateClinicHourDto dto, 
            bool cancelConflictingBookings)
        {
            // Validate times
            if (dto.EndTime <= dto.StartTime)
                throw new InvalidOperationException("End time must be after start time");

            // Check if hours already exist for this date
            var existingHours = await _context.ClinicHours
                .FirstOrDefaultAsync(ch => ch.DoctorId == doctorId && ch.Date.Date == dto.Date.Date);

            if (existingHours != null)
                throw new InvalidOperationException("Clinic hours already exist for this date");

            // Get conflicting bookings for this specific date
            var conflictingBookings = await GetConflictingBookingsForDateAsync(
                doctorId, dto.Date, dto.StartTime, dto.EndTime);

            // If conflicts exist and user wants to cancel them
            if (conflictingBookings.Count > 0 && cancelConflictingBookings)
            {
                var bookingIds = conflictingBookings.Select(b => b.Id).ToList();
                var bookingsToCancel = await _context.Bookings
                    .Where(b => bookingIds.Contains(b.Id))
                    .ToListAsync();

                foreach (var booking in bookingsToCancel)
                {
                    booking.Status = BookingStatus.Cancelled;
                }
            }
            else if (conflictingBookings.Count > 0 && !cancelConflictingBookings)
            {
                throw new InvalidOperationException($"{conflictingBookings.Count} booking(s) will fall outside new hours. Please cancel them first.");
            }

            // Create new clinic hour entry
            var clinicHour = new ClinicHour
            {
                DoctorId = doctorId,
                Date = dto.Date.Date,
                StartTime = dto.StartTime,
                EndTime = dto.EndTime,
                IsHoliday = dto.IsHoliday,
                Notes = dto.Notes ?? string.Empty
            };

            _context.ClinicHours.Add(clinicHour);
            await _context.SaveChangesAsync();

            return new ClinicHourDto
            {
                Id = clinicHour.Id,
                Date = clinicHour.Date,
                StartTime = clinicHour.StartTime,
                EndTime = clinicHour.EndTime,
                IsHoliday = clinicHour.IsHoliday,
                Notes = clinicHour.Notes
            };
        }

        // Get all date-specific clinic hours for a doctor
        public async Task<List<ClinicHourDto>> GetDateSpecificHoursAsync(int doctorId)
        {
            var clinicHours = await _context.ClinicHours
                .Where(ch => ch.DoctorId == doctorId)
                .OrderBy(ch => ch.Date)
                .ToListAsync();

            return clinicHours.Select(ch => new ClinicHourDto
            {
                Id = ch.Id,
                Date = ch.Date,
                StartTime = ch.StartTime,
                EndTime = ch.EndTime,
                IsHoliday = ch.IsHoliday,
                Notes = ch.Notes
            }).ToList();
        }

        // Get clinic hours for a specific date (returns null if no override exists)
        public async Task<ClinicHourDto> GetClinicHoursForDateAsync(int doctorId, DateTime date)
        {
            var clinicHour = await _context.ClinicHours
                .FirstOrDefaultAsync(ch => ch.DoctorId == doctorId && ch.Date.Date == date.Date);

            if (clinicHour == null)
                return null;

            return new ClinicHourDto
            {
                Id = clinicHour.Id,
                Date = clinicHour.Date,
                StartTime = clinicHour.StartTime,
                EndTime = clinicHour.EndTime,
                IsHoliday = clinicHour.IsHoliday,
                Notes = clinicHour.Notes
            };
        }

        // Delete date-specific clinic hours
        public async Task<bool> DeleteDateSpecificHoursAsync(int doctorId, int clinicHourId)
        {
            var clinicHour = await _context.ClinicHours
                .FirstOrDefaultAsync(ch => ch.Id == clinicHourId && ch.DoctorId == doctorId);

            if (clinicHour == null)
                return false;

            _context.ClinicHours.Remove(clinicHour);
            await _context.SaveChangesAsync();
            return true;
        }

        // Get bookings that will conflict with new hours for a specific date
        public async Task<List<BookingDto>> GetConflictingBookingsForDateAsync(
            int doctorId, 
            DateTime date, 
            TimeSpan startTime, 
            TimeSpan endTime)
        {
            // Get all bookings for this specific date
            var bookingsOnDate = await _context.Bookings
                .Include(b => b.Patient)
                .ThenInclude(p => p.User)
                .Include(b => b.Doctor)
                .Include(b => b.Payment)
                .Where(b => b.DoctorId == doctorId &&
                    b.StartDateTime.Date == date.Date &&
                    (b.Status == BookingStatus.Pending || b.Status == BookingStatus.Confirmed))
                .ToListAsync();

            // Filter bookings that fall outside new hours
            var conflictingBookings = bookingsOnDate
                .Where(b =>
                {
                    var bookingStartTime = b.StartDateTime.TimeOfDay;
                    var bookingEndTime = b.EndDateTime.TimeOfDay;
                    return bookingStartTime < startTime || bookingEndTime > endTime;
                })
                .Select(MapBookingToDto)
                .ToList();

            return conflictingBookings;
        }

        private BookingDto MapBookingToDto(Booking booking)
        {
            return new BookingDto
            {
                Id = booking.Id,
                PatientId = booking.PatientId,
                PatientName = booking.Patient.User.FullName,
                PatientEmail = booking.Patient.User.Email,
                PatientPhone = $"{booking.Patient.CountryCode}{booking.Patient.PhoneNumber}",
                PatientPhotoUrl = booking.Patient.PhotoUrl,
                PatientIllnessHistory = booking.Patient.IllnessHistory,
                StartDateTime = booking.StartDateTime,
                EndDateTime = booking.EndDateTime,
                Status = booking.Status,
                Reason = booking.Reason,
                CreatedDateTime = booking.CreatedDateTime,
                PaymentAmount = booking.Payment?.AmountInINR,
                PaymentStatus = booking.Payment?.Status.ToString()
            };
        }
    }
}

