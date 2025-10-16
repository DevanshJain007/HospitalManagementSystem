using Backend.DTOs;
using Backend.Models;
using DoctorPatientSystem.Data;
using Microsoft.EntityFrameworkCore;

namespace Backend.Services
{
    public class BookingService : IBookingService
    {
        private readonly AppDbContext _context;
        private readonly ILogger<BookingService> _logger;

        public BookingService(AppDbContext context, ILogger<BookingService> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task<BookingDto> CreateBookingAsync(int patientId, CreateBookingDto dto)
        {
            var patient = await _context.Patients
                .Include(p => p.User)
                .FirstOrDefaultAsync(p => p.Id == patientId);

            if (patient == null)
                throw new ArgumentException("Patient not found");


            ///is it required here? no
            //if (patient.User.IsBlocked)
            //    throw new InvalidOperationException("Patient is blocked and cannot make bookings");

            // Check if patient already has an active booking
            var existingBooking = await _context.Bookings
                .FirstOrDefaultAsync(b => b.PatientId == patientId && 
                    (b.Status == BookingStatus.Pending || b.Status == BookingStatus.Confirmed));

            if (existingBooking != null)
                throw new InvalidOperationException("Patient already has an active booking");
          
            // Get doctor (assuming single doctor for now)
            var doctor = await _context.Doctors.FirstOrDefaultAsync();
            if (doctor == null)
                throw new InvalidOperationException("No doctor found");

            // Check if doctor is on vacation during the requested date
            var isOnVacation = await IsDoctorOnVacationAsync(doctor.Id, dto.StartDateTime.Date);
            if (isOnVacation)
                throw new InvalidOperationException("Doctor is on vacation during this period. Please select another date.");

            // Validate slot availability
            if (!await IsSlotAvailableAsync(doctor.Id, dto.StartDateTime, dto.EndDateTime))
                throw new InvalidOperationException("Slot is not available");

            // Validate booking is within advance booking limit
            var maxAdvanceDate = DateTime.Today.AddDays(doctor.MaxAdvanceDays);
            if (dto.StartDateTime.Date > maxAdvanceDate)
                throw new InvalidOperationException($"Cannot book more than {doctor.MaxAdvanceDays} days in advance");

            // Validate booking is not in the past
            if (dto.StartDateTime <= DateTime.Now)
                throw new InvalidOperationException("Cannot book in the past");

            var booking = new Booking
            {
                PatientId = patientId,
                DoctorId = doctor.Id,
                StartDateTime = dto.StartDateTime,
                EndDateTime = dto.EndDateTime,
                Reason = dto.Reason,
                Status = BookingStatus.Pending
            };

            _context.Bookings.Add(booking);
            await _context.SaveChangesAsync();

            return await GetBookingByIdAsync(booking.Id);
        }

        public async Task<BookingDto> UpdateBookingAsync(int bookingId, int patientId, UpdateBookingDto dto)
        {
            var booking = await _context.Bookings
                .Include(b => b.Patient)
                .ThenInclude(p => p.User)
                .Include(b => b.Doctor)
                .FirstOrDefaultAsync(b => b.Id == bookingId && b.PatientId == patientId);

            if (booking == null)
                throw new ArgumentException("Booking not found");

            if (!await IsBookingEditableAsync(bookingId, patientId))
                throw new InvalidOperationException("Booking cannot be edited");

            // Check if doctor is on vacation during the new requested date
            var isOnVacation = await IsDoctorOnVacationAsync(booking.DoctorId, dto.StartDateTime.Date);
            if (isOnVacation)
                throw new InvalidOperationException("Doctor is on vacation during this period. Please select another date.");

            // Check slot availability (excluding current booking)
            if (!await IsSlotAvailableAsync(booking.DoctorId, dto.StartDateTime, dto.EndDateTime, bookingId))
                throw new InvalidOperationException("Slot is not available");

            booking.Reason = dto.Reason;
            booking.StartDateTime = dto.StartDateTime;
            booking.EndDateTime = dto.EndDateTime;

            await _context.SaveChangesAsync();
            return await GetBookingByIdAsync(bookingId);
        }

        public async Task<bool> CancelBookingAsync(int bookingId, int patientId)
        {
            var booking = await _context.Bookings
                .FirstOrDefaultAsync(b => b.Id == bookingId && b.PatientId == patientId);

            if (booking == null)
                return false;

            if (booking.Status == BookingStatus.Completed)
                throw new InvalidOperationException("Cannot cancel completed booking");

            booking.Status = BookingStatus.Cancelled;
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<BookingDto> ChangeBookingStatusAsync(int bookingId, BookingStatus status)
        {
            var booking = await _context.Bookings
                .Include(b => b.Patient)
                .ThenInclude(p => p.User)
                .Include(b => b.Doctor)
                .FirstOrDefaultAsync(b => b.Id == bookingId);

            if (booking == null)
                throw new ArgumentException("Booking not found");

            booking.Status = status;
            await _context.SaveChangesAsync();

            return await GetBookingByIdAsync(bookingId);
        }

        public async Task<List<BookingDto>> GetPatientBookingsAsync(int patientId, BookingFilterDto filter)
        {
            var query = _context.Bookings
                .Include(b => b.Patient)
                .ThenInclude(p => p.User)
                .Include(b => b.Doctor)
                .Include(b => b.Payment)
                .Where(b => b.PatientId == patientId);

            // Apply filters
            if (filter.Filter == "upcoming")
            {
                query = query.Where(b => b.StartDateTime > DateTime.Now && 
                    (b.Status == BookingStatus.Pending || b.Status == BookingStatus.Confirmed));
            }
            else if (filter.Filter == "completed")
            {
                query = query.Where(b => b.Status == BookingStatus.Completed);
            }

            if (filter.StartDate.HasValue)
                query = query.Where(b => b.StartDateTime >= filter.StartDate.Value);

            if (filter.EndDate.HasValue)
                query = query.Where(b => b.StartDateTime <= filter.EndDate.Value);

            var bookings = await query
                .OrderByDescending(b => b.StartDateTime)
                .ToListAsync();

            return bookings.Select(MapToDto).ToList();
        }

        public async Task<List<BookingDto>> GetDoctorBookingsAsync(int doctorId, BookingFilterDto filter)
        {
            var query = _context.Bookings
                .Include(b => b.Patient)
                .ThenInclude(p => p.User)
                .Include(b => b.Doctor)
                .Include(b => b.Payment)
                .Where(b => b.DoctorId == doctorId);

            // Apply filters
            if (filter.Filter == "upcoming")
            {
                query = query.Where(b => b.StartDateTime > DateTime.Now && 
                    (b.Status == BookingStatus.Pending || b.Status == BookingStatus.Confirmed));
            }
            else if (filter.Filter == "completed")
            {
                query = query.Where(b => b.Status == BookingStatus.Completed);
            }

            if (filter.StartDate.HasValue)
                query = query.Where(b => b.StartDateTime >= filter.StartDate.Value);

            if (filter.EndDate.HasValue)
                query = query.Where(b => b.StartDateTime <= filter.EndDate.Value);

            var bookings = await query
                .OrderByDescending(b => b.StartDateTime)
                .ToListAsync();

            return bookings.Select(MapToDto).ToList();
        }

        public async Task<List<BookingCalendarDto>> GetBookingsForCalendarAsync(int doctorId, BookingFilterDto filter)
        {
            var query = _context.Bookings
                .Include(b => b.Patient)
                .ThenInclude(p => p.User)
                .Where(b => b.DoctorId == doctorId);

            // Apply filters
            if (filter.Filter == "upcoming")
            {
                query = query.Where(b => b.StartDateTime > DateTime.Now && 
                    (b.Status == BookingStatus.Pending || b.Status == BookingStatus.Confirmed));
            }
            else if (filter.Filter == "completed")
            {
                query = query.Where(b => b.Status == BookingStatus.Completed);
            }

            var bookings = await query.ToListAsync();

            return bookings.Select(b => new BookingCalendarDto
            {
                Id = b.Id,
                Title = $"{b.Patient.User.FullName} - {b.Reason}",
                Start = b.StartDateTime,
                End = b.EndDateTime,
                Color = GetBookingColor(b.Status),
                Status = b.Status.ToString(),
                PatientName = b.Patient.User.FullName,
                PatientPhotoUrl = b.Patient.PhotoUrl,
                Reason = b.Reason
            }).ToList();
        }

        public async Task<BookingDto> GetBookingByIdAsync(int bookingId)
        {
            var booking = await _context.Bookings
                .Include(b => b.Patient)
                .ThenInclude(p => p.User)
                .Include(b => b.Doctor)
                .Include(b => b.Payment)
                .FirstOrDefaultAsync(b => b.Id == bookingId);

            if (booking == null)
                throw new ArgumentException("Booking not found");

            return MapToDto(booking);
        }

        public async Task<bool> IsSlotAvailableAsync(int doctorId, DateTime startDateTime, DateTime endDateTime, int? excludeBookingId = null)
        {
            var query = _context.Bookings
                .Where(b => b.DoctorId == doctorId &&
                    b.Status != BookingStatus.Cancelled &&
                    b.Status != BookingStatus.Rejected &&
                    ((b.StartDateTime < endDateTime && b.EndDateTime > startDateTime)));

            if (excludeBookingId.HasValue)
                query = query.Where(b => b.Id != excludeBookingId.Value);

            var conflictingBooking = await query.FirstOrDefaultAsync();
            return conflictingBooking == null;
        }

        public async Task<List<DateTime>> GetAvailableSlotsAsync(int doctorId, DateTime date)
        {
            _logger.LogInformation("GetAvailableSlotsAsync called with doctorId: {DoctorId}, date: {Date}", doctorId, date);
            
            var doctor = await _context.Doctors.FirstOrDefaultAsync(d => d.Id == doctorId);
            if (doctor == null) 
            {
                _logger.LogWarning("Doctor not found with ID: {DoctorId}", doctorId);
                return new List<DateTime>();
            }

            // Check if doctor is on vacation on this date
            var isOnVacation = await IsDoctorOnVacationAsync(doctorId, date.Date);
            if (isOnVacation)
            {
                _logger.LogInformation("Doctor is on vacation on {Date}", date.Date);
                return new List<DateTime>();
            }

            // Check for date-specific clinic hours first
            var dateSpecificHours = await _context.ClinicHours
                .FirstOrDefaultAsync(ch => ch.DoctorId == doctorId && ch.Date.Date == date.Date);

            TimeSpan clinicStartTime;
            TimeSpan clinicEndTime;

            if (dateSpecificHours != null)
            {
                // Use date-specific hours if available
                if (dateSpecificHours.IsHoliday)
                {
                    _logger.LogInformation("Clinic is marked as holiday on {Date}", date.Date);
                    return new List<DateTime>();
                }

                clinicStartTime = dateSpecificHours.StartTime;
                clinicEndTime = dateSpecificHours.EndTime;
                _logger.LogInformation("Using date-specific hours - StartTime: {StartTime}, EndTime: {EndTime}", 
                    clinicStartTime, clinicEndTime);
            }
            else
            {
                // Use default doctor hours
                clinicStartTime = doctor.ClinicStartTime;
                clinicEndTime = doctor.ClinicEndTime;
                _logger.LogInformation("Using default hours - StartTime: {StartTime}, EndTime: {EndTime}", 
                    clinicStartTime, clinicEndTime);
            }

            var slots = new List<DateTime>();
            var startTime = date.Date.Add(clinicStartTime);
            var endTime = date.Date.Add(clinicEndTime);
            var slotDuration = TimeSpan.FromMinutes(doctor.SlotDurationMinutes);

            _logger.LogInformation("Calculated times - StartTime: {StartTime}, EndTime: {EndTime}, SlotDuration: {SlotDuration}", 
                startTime, endTime, slotDuration);

            for (var time = startTime; time.Add(slotDuration) <= endTime; time = time.Add(slotDuration))
            {
                var isAvailable = await IsSlotAvailableAsync(doctorId, time, time.Add(slotDuration));
                _logger.LogInformation("Checking slot {Time} - Available: {IsAvailable}", time, isAvailable);
                
                if (isAvailable)
                {
                    slots.Add(time);
                }
            }

            _logger.LogInformation("Generated {SlotCount} available slots", slots.Count);
            return slots;
        }

        public async Task<BookingDto> CreateRevisitBookingAsync(int doctorId, RevisitBookingDto dto)
        {
            var originalBooking = await _context.Bookings
                .Include(b => b.Patient)
                .FirstOrDefaultAsync(b => b.Id == dto.OriginalBookingId && b.DoctorId == doctorId);

            if (originalBooking == null)
                throw new ArgumentException("Original booking not found");

            if (!await IsSlotAvailableAsync(doctorId, dto.StartDateTime, dto.EndDateTime))
                throw new InvalidOperationException("Slot is not available");

            var revisitBooking = new Booking
            {
                PatientId = originalBooking.PatientId,
                DoctorId = doctorId,
                StartDateTime = dto.StartDateTime,
                EndDateTime = dto.EndDateTime,
                Reason = dto.Reason ?? "Revisit appointment",
                Status = BookingStatus.Confirmed // Doctor creates it as confirmed
            };

            _context.Bookings.Add(revisitBooking);
            await _context.SaveChangesAsync();

            return await GetBookingByIdAsync(revisitBooking.Id);
        }

        public async Task<bool> CanPatientBookAsync(int patientId)
        {
            var patient = await _context.Patients
                .Include(p => p.User)
                .FirstOrDefaultAsync(p => p.Id == patientId);

            if (patient == null || patient.User.IsBlocked)
                return false;

            var activeBooking = await _context.Bookings
                .FirstOrDefaultAsync(b => b.PatientId == patientId && 
                    (b.Status == BookingStatus.Pending || b.Status == BookingStatus.Confirmed));

            return activeBooking == null;
        }

        public async Task<bool> IsBookingEditableAsync(int bookingId, int patientId)
        {
            var booking = await _context.Bookings
                .FirstOrDefaultAsync(b => b.Id == bookingId && b.PatientId == patientId);

            if (booking == null)
                return false;

            // Can only edit if booking is pending and not in the past
            return booking.Status == BookingStatus.Pending && booking.StartDateTime > DateTime.Now;
        }

        private BookingDto MapToDto(Booking booking)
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

        // Helper method to check if doctor is on vacation on a specific date
        private async Task<bool> IsDoctorOnVacationAsync(int doctorId, DateTime date)
        {
            return await _context.DoctorVacations
                .AnyAsync(v => v.DoctorId == doctorId &&
                    v.IsActive &&
                    date.Date >= v.StartDate.Date &&
                    date.Date <= v.EndDate.Date);
        }

        private string GetBookingColor(BookingStatus status)
        {
            return status switch
            {
                BookingStatus.Pending => "#ffc107", // Mustard yellow
                BookingStatus.Confirmed => "#007bff", // Blue
                BookingStatus.Completed => "#6c757d", // Grey
                BookingStatus.Rejected => "#dc3545", // Red
                BookingStatus.Cancelled => "#fd7e14", // Orange
                _ => "#6c757d"
            };
        }
    }
}

