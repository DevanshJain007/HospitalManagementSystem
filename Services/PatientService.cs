using Backend.DTOs;
using Backend.Models;
using DoctorPatientSystem.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Backend.Services
{
    public class PatientService : IPatientService
    {
        private readonly AppDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ILogger<PatientService> _logger;

        public PatientService(
            AppDbContext context, 
            UserManager<ApplicationUser> userManager,
            ILogger<PatientService> logger)
        {
            _context = context;
            _userManager = userManager;
            _logger = logger;
        }

        public async Task<List<PatientListDto>> GetAllPatientsAsync()
        {
            var patients = await _context.Patients
                .Include(p => p.User)
                .OrderByDescending(p => p.User.CreatedAt)
                .ToListAsync();

            return patients.Select(MapToListDto).ToList();
        }

        public async Task<PatientDetailDto> GetPatientByIdAsync(int patientId)
        {
            var patient = await _context.Patients
                .Include(p => p.User)
                .Include(p => p.Bookings)
                .ThenInclude(b => b.Payment)
                .FirstOrDefaultAsync(p => p.Id == patientId);

            if (patient == null)
                throw new ArgumentException("Patient not found");

            return MapToDetailDto(patient);
        }

        public async Task<PatientDetailDto> UpdatePatientAsync(int patientId, UpdatePatientDto dto)
        {
            var patient = await _context.Patients
                .Include(p => p.User)
                .FirstOrDefaultAsync(p => p.Id == patientId);

            if (patient == null)
                throw new ArgumentException("Patient not found");

            // Update user information if provided
            if (!string.IsNullOrEmpty(dto.FirstName) && !string.IsNullOrEmpty(dto.LastName))
            {
                patient.User.FullName = $"{dto.FirstName} {dto.LastName}";
            }

            // Update illness history if provided
            if (dto.IllnessHistory != null)
            {
                patient.IllnessHistory = dto.IllnessHistory;
            }

            // Handle photo upload if provided
            if (dto.Picture != null)
            {
                var photoUrl = await SavePatientPhotoAsync(dto.Picture, patientId);
                patient.PhotoUrl = photoUrl;
            }

            await _context.SaveChangesAsync();
            return await GetPatientByIdAsync(patientId);
        }

        public async Task<bool> BlockPatientAsync(int patientId, bool isBlocked)
        {
            var patient = await _context.Patients
                .Include(p => p.User)
                .FirstOrDefaultAsync(p => p.Id == patientId);

            if (patient == null)
                return false;

            patient.User.IsBlocked = isBlocked;
            await _context.SaveChangesAsync();

            // If blocking, cancel all pending bookings
            if (isBlocked)
            {
                var pendingBookings = await _context.Bookings
                    .Where(b => b.PatientId == patientId && 
                        (b.Status == BookingStatus.Pending || b.Status == BookingStatus.Confirmed))
                    .ToListAsync();

                foreach (var booking in pendingBookings)
                {
                    booking.Status = BookingStatus.Cancelled;
                }

                await _context.SaveChangesAsync();
            }

            return true;
        }

        public async Task<bool> CheckEmailExistsAsync(string email)
        {
            return await _context.Users.AnyAsync(u => u.Email == email);
        }

        public async Task<bool> CheckPhoneExistsAsync(string countryCode, string phoneNumber)
        {
            return await _context.Patients.AnyAsync(p => 
                p.CountryCode == countryCode && p.PhoneNumber == phoneNumber);
        }

        public async Task<PatientDetailDto> GetPatientByUserIdAsync(string userId)
        {
            var patient = await _context.Patients
                .Include(p => p.User)
                .Include(p => p.Bookings)
                .ThenInclude(b => b.Payment)
                .FirstOrDefaultAsync(p => p.UserId == userId);

            if (patient == null)
                throw new ArgumentException("Patient not found");

            return MapToDetailDto(patient);
        }

        private PatientListDto MapToListDto(Patient patient)
        {
            return new PatientListDto
            {
                Id = patient.Id,
                FullName = patient.User.FullName,
                Email = patient.User.Email,
                PhoneNumber = patient.PhoneNumber,
                CountryCode = patient.CountryCode,
                DateOfBirth = patient.DateOfBirth,
                Gender = patient.Gender,
                IsBlocked = patient.User.IsBlocked,
                CreatedAt = patient.User.CreatedAt,
                PhotoUrl = patient.PhotoUrl
            };
        }

        private PatientDetailDto MapToDetailDto(Patient patient)
        {
            var fullName = patient.User.FullName ?? string.Empty;
            var nameParts = string.IsNullOrWhiteSpace(fullName) 
                ? new[] { string.Empty, string.Empty } 
                : fullName.Split(' ', 2);
            
            var firstName = nameParts.Length > 0 && !string.IsNullOrWhiteSpace(nameParts[0]) 
                ? nameParts[0] 
                : patient.User.Email?.Split('@')[0] ?? string.Empty;
            var lastName = nameParts.Length > 1 ? nameParts[1] : string.Empty;

            return new PatientDetailDto
            {
                Id = patient.Id,
                FullName = patient.User.FullName,
                FirstName = firstName,
                LastName = lastName,
                Email = patient.User.Email,
                PhoneNumber = patient.PhoneNumber,
                CountryCode = patient.CountryCode,
                DateOfBirth = patient.DateOfBirth,
                Gender = patient.Gender,
                IllnessHistory = patient.IllnessHistory,
                PhotoUrl = patient.PhotoUrl,
                IsBlocked = patient.User.IsBlocked,
                CreatedAt = patient.User.CreatedAt,
                Bookings = patient.Bookings?.Select(b => new BookingDto
                {
                    Id = b.Id,
                    PatientId = b.PatientId,
                    PatientName = patient.User.FullName,
                    PatientEmail = patient.User.Email,
                    PatientPhone = $"{patient.CountryCode}{patient.PhoneNumber}",
                    PatientPhotoUrl = patient.PhotoUrl,
                    PatientIllnessHistory = patient.IllnessHistory,
                    StartDateTime = b.StartDateTime,
                    EndDateTime = b.EndDateTime,
                    Status = b.Status,
                    Reason = b.Reason,
                    CreatedDateTime = b.CreatedDateTime,
                    PaymentAmount = b.Payment?.AmountInINR,
                    PaymentStatus = b.Payment?.Status.ToString()
                }).ToList() ?? new List<BookingDto>()
            };
        }

        private async Task<string> SavePatientPhotoAsync(IFormFile photo, int patientId)
        {
            var uploadsFolder = Path.Combine("wwwroot", "uploads", "patients");
            Directory.CreateDirectory(uploadsFolder);

            var fileName = $"patient_{patientId}_{DateTime.Now:yyyyMMddHHmmss}{Path.GetExtension(photo.FileName)}";
            var filePath = Path.Combine(uploadsFolder, fileName);

            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await photo.CopyToAsync(stream);
            }

            return $"/uploads/patients/{fileName}";
        }
    }
}

