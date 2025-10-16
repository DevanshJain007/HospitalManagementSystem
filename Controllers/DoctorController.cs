using Backend.DTOs;
using Backend.Services;
using DoctorPatientSystem.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Backend.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "Doctor")]
    public class DoctorController : ControllerBase
    {
        private readonly IDoctorService _doctorService;
        private readonly AppDbContext _context;
        private readonly ILogger<DoctorController> _logger;

        public DoctorController(
            IDoctorService doctorService,
            AppDbContext context,
            ILogger<DoctorController> logger)
        {
            _doctorService = doctorService;
            _context = context;
            _logger = logger;
        }

        // GET: api/doctor/profile
        // Get current doctor's profile including clinic settings
        [HttpGet("profile")]
        public async Task<ActionResult<DoctorProfileDto>> GetProfile()
        {
            try
            {
                var doctorId = await GetCurrentDoctorIdAsync();
                if (doctorId == 0)
                    return BadRequest(new { message = "Doctor not found" });

                var profile = await _doctorService.GetDoctorProfileAsync(doctorId);
                return Ok(profile);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting doctor profile");
                return StatusCode(500, new { message = "Internal server error" });
            }
        }

        // PUT: api/doctor/profile
        // Update basic doctor profile (not clinic hours)
        [HttpPut("profile")]
        public async Task<ActionResult<DoctorProfileDto>> UpdateProfile(UpdateDoctorProfileDto dto)
        {
            try
            {
                var doctorId = await GetCurrentDoctorIdAsync();
                if (doctorId == 0)
                    return BadRequest(new { message = "Doctor not found" });

                var profile = await _doctorService.UpdateDoctorProfileAsync(doctorId, dto);
                return Ok(profile);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating doctor profile");
                return StatusCode(500, new { message = "Internal server error" });
            }
        }

        // POST: api/doctor/clinic-hours/check-conflicts
        // Check what bookings will be affected by new clinic hours
        // This is called BEFORE updating to show the popup with conflicts
        [HttpPost("clinic-hours/check-conflicts")]
        public async Task<ActionResult<ClinicHoursUpdateResultDto>> CheckClinicHoursConflicts(UpdateDoctorProfileDto dto)
        {
            try
            {
                var doctorId = await GetCurrentDoctorIdAsync();
                if (doctorId == 0)
                    return BadRequest(new { message = "Doctor not found" });

                // Validate that times are provided
                if (!dto.ClinicStartTime.HasValue || !dto.ClinicEndTime.HasValue)
                    return BadRequest(new { message = "Start time and end time are required" });

                // Get conflicting bookings without actually updating
                var conflicts = await _doctorService.GetConflictingBookingsAsync(
                    doctorId,
                    dto.ClinicStartTime.Value,
                    dto.ClinicEndTime.Value);

                var result = new ClinicHoursUpdateResultDto
                {
                    HasConflicts = conflicts.Count > 0,
                    ConflictingBookings = conflicts,
                    Message = conflicts.Count > 0
                        ? $"{conflicts.Count} booking(s) will fall outside new clinic hours"
                        : "No conflicts found"
                };

                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error checking clinic hours conflicts");
                return StatusCode(500, new { message = "Internal server error" });
            }
        }

        // PUT: api/doctor/clinic-hours
        // Actually update clinic hours
        // Query param: cancelConflicts=true/false (whether to cancel conflicting bookings)
        [HttpPut("clinic-hours")]
        public async Task<ActionResult<ClinicHoursUpdateResultDto>> UpdateClinicHours(
            UpdateDoctorProfileDto dto,
            [FromQuery] bool cancelConflicts = false)
        {
            try
            {
                var doctorId = await GetCurrentDoctorIdAsync();
                if (doctorId == 0)
                    return BadRequest(new { message = "Doctor not found" });

                // Validate required fields
                if (!dto.ClinicStartTime.HasValue || !dto.ClinicEndTime.HasValue)
                    return BadRequest(new { message = "Start time and end time are required" });

                var result = await _doctorService.UpdateClinicHoursAsync(doctorId, dto, cancelConflicts);

                // If there are conflicts and user didn't choose to cancel, return 400
                if (result.HasConflicts && !cancelConflicts)
                    return BadRequest(result);

                return Ok(result);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating clinic hours");
                return StatusCode(500, new { message = "Internal server error" });
            }
        }

        // POST: api/doctor/vacations
        // Create a new vacation period
        [HttpPost("vacations")]
        public async Task<ActionResult<DoctorVacationDto>> CreateVacation(CreateVacationDto dto)
        {
            try
            {
                var doctorId = await GetCurrentDoctorIdAsync();
                if (doctorId == 0)
                    return BadRequest(new { message = "Doctor not found" });

                var vacation = await _doctorService.CreateVacationAsync(doctorId, dto);
                return CreatedAtAction(nameof(GetVacations), new { id = vacation.Id }, vacation);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating vacation");
                return StatusCode(500, new { message = "Internal server error" });
            }
        }

        // GET: api/doctor/vacations
        // Get all vacation periods for current doctor
        [HttpGet("vacations")]
        public async Task<ActionResult<List<DoctorVacationDto>>> GetVacations()
        {
            try
            {
                var doctorId = await GetCurrentDoctorIdAsync();
                if (doctorId == 0)
                    return BadRequest(new { message = "Doctor not found" });

                var vacations = await _doctorService.GetDoctorVacationsAsync(doctorId);
                return Ok(vacations);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting vacations");
                return StatusCode(500, new { message = "Internal server error" });
            }
        }

        // PUT: api/doctor/vacations/{id}
        // Update an existing vacation period
        [HttpPut("vacations/{id}")]
        public async Task<ActionResult<DoctorVacationDto>> UpdateVacation(int id, UpdateVacationDto dto)
        {
            try
            {
                if (id != dto.VacationId)
                    return BadRequest(new { message = "Vacation ID mismatch" });

                var doctorId = await GetCurrentDoctorIdAsync();
                if (doctorId == 0)
                    return BadRequest(new { message = "Doctor not found" });

                var vacation = await _doctorService.UpdateVacationAsync(doctorId, dto);
                return Ok(vacation);
            }
            catch (ArgumentException ex)
            {
                return NotFound(new { message = ex.Message });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating vacation");
                return StatusCode(500, new { message = "Internal server error" });
            }
        }

        // DELETE: api/doctor/vacations/{id}
        // Delete a vacation period
        // If bookings exist during this period, it will be soft-deleted (marked inactive)
        [HttpDelete("vacations/{id}")]
        public async Task<ActionResult> DeleteVacation(int id)
        {
            try
            {
                var doctorId = await GetCurrentDoctorIdAsync();
                if (doctorId == 0)
                    return BadRequest(new { message = "Doctor not found" });

                var success = await _doctorService.DeleteVacationAsync(doctorId, id);
                if (!success)
                    return NotFound(new { message = "Vacation not found" });

                return Ok(new { message = "Vacation deleted successfully" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting vacation");
                return StatusCode(500, new { message = "Internal server error" });
            }
        }

        // POST: api/doctor/date-specific-hours/check-conflicts
        // Check conflicts before creating date-specific hours
        [HttpPost("date-specific-hours/check-conflicts")]
        public async Task<ActionResult<List<BookingDto>>> CheckDateSpecificHoursConflicts(CreateClinicHourDto dto)
        {
            try
            {
                var doctorId = await GetCurrentDoctorIdAsync();
                if (doctorId == 0)
                    return BadRequest(new { message = "Doctor not found" });

                var conflicts = await _doctorService.GetConflictingBookingsForDateAsync(
                    doctorId,
                    dto.Date,
                    dto.StartTime,
                    dto.EndTime);

                return Ok(conflicts);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error checking date-specific hours conflicts");
                return StatusCode(500, new { message = "Internal server error" });
            }
        }

        // POST: api/doctor/date-specific-hours
        // Create date-specific clinic hours
        [HttpPost("date-specific-hours")]
        public async Task<ActionResult<ClinicHourDto>> CreateDateSpecificHours(
            CreateClinicHourDto dto,
            [FromQuery] bool cancelConflicts = false)
        {
            try
            {
                var doctorId = await GetCurrentDoctorIdAsync();
                if (doctorId == 0)
                    return BadRequest(new { message = "Doctor not found" });

                var clinicHour = await _doctorService.CreateDateSpecificHoursAsync(doctorId, dto, cancelConflicts);
                return CreatedAtAction(nameof(GetDateSpecificHours), new { id = clinicHour.Id }, clinicHour);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating date-specific hours");
                return StatusCode(500, new { message = "Internal server error" });
            }
        }

        // GET: api/doctor/date-specific-hours
        // Get all date-specific clinic hours
        [HttpGet("date-specific-hours")]
        public async Task<ActionResult<List<ClinicHourDto>>> GetDateSpecificHours()
        {
            try
            {
                var doctorId = await GetCurrentDoctorIdAsync();
                if (doctorId == 0)
                    return BadRequest(new { message = "Doctor not found" });

                var clinicHours = await _doctorService.GetDateSpecificHoursAsync(doctorId);
                return Ok(clinicHours);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting date-specific hours");
                return StatusCode(500, new { message = "Internal server error" });
            }
        }

        // GET: api/doctor/date-specific-hours/date/{date}
        // Get clinic hours for a specific date
        [HttpGet("date-specific-hours/date/{date}")]
        public async Task<ActionResult<ClinicHourDto>> GetClinicHoursForDate(DateTime date)
        {
            try
            {
                var doctorId = await GetCurrentDoctorIdAsync();
                if (doctorId == 0)
                    return BadRequest(new { message = "Doctor not found" });

                var clinicHour = await _doctorService.GetClinicHoursForDateAsync(doctorId, date);
                
                if (clinicHour == null)
                    return NotFound(new { message = "No specific hours set for this date" });

                return Ok(clinicHour);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting clinic hours for date");
                return StatusCode(500, new { message = "Internal server error" });
            }
        }

        // DELETE: api/doctor/date-specific-hours/{id}
        // Delete date-specific clinic hours
        [HttpDelete("date-specific-hours/{id}")]
        public async Task<ActionResult> DeleteDateSpecificHours(int id)
        {
            try
            {
                var doctorId = await GetCurrentDoctorIdAsync();
                if (doctorId == 0)
                    return BadRequest(new { message = "Doctor not found" });

                var success = await _doctorService.DeleteDateSpecificHoursAsync(doctorId, id);
                if (!success)
                    return NotFound(new { message = "Clinic hours not found" });

                return Ok(new { message = "Date-specific hours deleted successfully" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting date-specific hours");
                return StatusCode(500, new { message = "Internal server error" });
            }
        }

        // Helper method to get current logged-in doctor's ID from JWT token
        private async Task<int> GetCurrentDoctorIdAsync()
        {
            var userId = User.FindFirst("user_id")?.Value;
            if (string.IsNullOrEmpty(userId))
                return 0;

            var doctor = await _context.Doctors
                .FirstOrDefaultAsync(d => d.UserId == userId);

            return doctor?.Id ?? 0;
        }
    }
}

