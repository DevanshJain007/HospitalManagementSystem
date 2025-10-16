using Backend.DTOs;
using Backend.Models;
using Backend.Services;
using DoctorPatientSystem.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Backend.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class BookingController : ControllerBase
    {
        private readonly IBookingService _bookingService;
        private readonly AppDbContext _context;
        private readonly ILogger<BookingController> _logger;

        public BookingController(IBookingService bookingService, AppDbContext context, ILogger<BookingController> logger)
        {
            _bookingService = bookingService;
            _context = context;
            _logger = logger;
        }


        /// <summary>
        /// The important concept i Learned is that make controller first you will get the idea how
        /// my services should have for eg in createbooking 
        /// and before that when you have to implement something ,Do that allast whatever you are creating Validate
        /// now come to booking while creating wonder how id will come through claims 
        /// then wonder patiendid come through that user id 
        /// so basically divide controller into three sections 
        /// 1 how will i Get User (How i am gonna get the data)
        /// 2 Check Patient can book (validation) ->one service for that 
        /// 3 the thing i want to do the actual work Atlast (Actual Work)-> another service for that 
        /// </summary>
       
        [HttpPost]
        [Authorize(Roles = "Patient")]
        public async Task<ActionResult<BookingDto>> CreateBooking(CreateBookingDto dto)
        {
            try
            {
                ///<summary>
                /// i was wondering here how it is getting the userId it is getting through claims FindFIrst
                ///where the claim store ? wondering ? -> in jwt token simple
                ///<summary/>
                var userId = User.FindFirst("user_id")?.Value;
                if (string.IsNullOrEmpty(userId))
                {
                    return Unauthorized();
                }

                // Get patient ID from user ID
                var patientId = await GetPatientIdFromUserIdAsync(userId);
                if (patientId == 0)
                {
                    return BadRequest(new { message = "Patient not found" });
                }

                // Check if patient can book
                if (!await _bookingService.CanPatientBookAsync(patientId))
                {
                    return BadRequest(new { message = "Patient already has an active booking or is blocked" });
                }

                var booking = await _bookingService.CreateBookingAsync(patientId, dto);
                return CreatedAtAction(nameof(GetBooking), new { id = booking.Id }, booking);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating booking");
                return StatusCode(500, new { message = "Internal server error" });
            }
        }

        [HttpGet("patient")]
        [Authorize(Roles = "Patient")]
        public async Task<ActionResult<List<BookingDto>>> GetPatientBookings([FromQuery] BookingFilterDto filter)
        {
            try
            {
                var userId = User.FindFirst("user_id")?.Value;
                _logger.LogInformation("GetPatientBookings called for userId: {UserId}", userId);
                
                if (string.IsNullOrEmpty(userId))
                {
                    _logger.LogWarning("No user_id found in token");
                    return Unauthorized();
                }

                var patientId = await GetPatientIdFromUserIdAsync(userId);
                _logger.LogInformation("Found patientId: {PatientId} for userId: {UserId}", patientId, userId);
                
                if (patientId == 0)
                {
                    _logger.LogWarning("No patient found for userId: {UserId}", userId);
                    return BadRequest(new { message = "Patient not found" });
                }

                var bookings = await _bookingService.GetPatientBookingsAsync(patientId, filter);
                _logger.LogInformation("Found {Count} bookings for patientId: {PatientId}", bookings.Count, patientId);
                return Ok(bookings);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting patient bookings");
                return StatusCode(500, new { message = "Internal server error" });
            }
        }

        [HttpGet("doctor")]
        [Authorize(Roles = "Doctor")]
        public async Task<ActionResult<List<BookingDto>>> GetDoctorBookings([FromQuery] BookingFilterDto filter)
        {
            try
            {
                var doctorId = await GetDoctorIdFromUserIdAsync();
                if (doctorId == 0)
                {
                    return BadRequest(new { message = "Doctor not found" });
                }

                var bookings = await _bookingService.GetDoctorBookingsAsync(doctorId, filter);
                return Ok(bookings);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting doctor bookings");
                return StatusCode(500, new { message = "Internal server error" });
            }
        }

        [HttpGet("calendar")]
        [Authorize(Roles = "Doctor")]
        public async Task<ActionResult<List<BookingCalendarDto>>> GetBookingsForCalendar([FromQuery] BookingFilterDto filter)
        {
            try
            {
                var doctorId = await GetDoctorIdFromUserIdAsync();
                if (doctorId == 0)
                {
                    return BadRequest(new { message = "Doctor not found" });
                }

                var bookings = await _bookingService.GetBookingsForCalendarAsync(doctorId, filter);
                return Ok(bookings);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting bookings for calendar");
                return StatusCode(500, new { message = "Internal server error" });
            }
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<BookingDto>> GetBooking(int id)
        {
            try
            {
                var booking = await _bookingService.GetBookingByIdAsync(id);
                return Ok(booking);
            }
            catch (ArgumentException)
            {
                return NotFound(new { message = "Booking not found" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting booking {BookingId}", id);
                return StatusCode(500, new { message = "Internal server error" });
            }
        }

        [HttpPut("{id}")]
        [Authorize(Roles = "Patient")]
        public async Task<ActionResult<BookingDto>> UpdateBooking(int id, UpdateBookingDto dto)
        {
            try
            {
                var userId = User.FindFirst("user_id")?.Value;
                if (string.IsNullOrEmpty(userId))
                {
                    return Unauthorized();
                }

                var patientId = await GetPatientIdFromUserIdAsync(userId);
                if (patientId == 0)
                {
                    return BadRequest(new { message = "Patient not found" });
                }

                var booking = await _bookingService.UpdateBookingAsync(id, patientId, dto);
                return Ok(booking);
            }
            catch (ArgumentException)
            {
                return NotFound(new { message = "Booking not found" });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating booking {BookingId}", id);
                return StatusCode(500, new { message = "Internal server error" });
            }
        }

        [HttpDelete("{id}")]
        [Authorize(Roles = "Patient")]
        public async Task<ActionResult> CancelBooking(int id)
        {
            try
            {
                var userId = User.FindFirst("user_id")?.Value;
                if (string.IsNullOrEmpty(userId))
                {
                    return Unauthorized();
                }

                var patientId = await GetPatientIdFromUserIdAsync(userId);
                if (patientId == 0)
                {
                    return BadRequest(new { message = "Patient not found" });
                }

                var success = await _bookingService.CancelBookingAsync(id, patientId);
                if (!success)
                {
                    return NotFound(new { message = "Booking not found" });
                }

                return Ok(new { message = "Booking cancelled successfully" });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error cancelling booking {BookingId}", id);
                return StatusCode(500, new { message = "Internal server error" });
            }
        }

        [HttpPut("{id}/status")]
        [Authorize(Roles = "Doctor")]
        public async Task<ActionResult<BookingDto>> ChangeBookingStatus(int id, [FromBody] BookingStatusDto dto)
        {
            try
            {
                _logger.LogInformation("ChangeBookingStatus called - ID: {Id}, DTO: {@Dto}", id, dto);
                
                if (dto == null)
                {
                    _logger.LogWarning("DTO is null");
                    return BadRequest(new { message = "Request body is required" });
                }

                if (id != dto.BookingId)
                {
                    _logger.LogWarning("ID mismatch - URL ID: {UrlId}, DTO ID: {DtoId}", id, dto.BookingId);
                    return BadRequest(new { message = "Booking ID mismatch", urlId = id, dtoId = dto.BookingId });
                }

                var booking = await _bookingService.ChangeBookingStatusAsync(id, dto.Status);
                return Ok(booking);
            }
            catch (ArgumentException ex)
            {
                _logger.LogWarning(ex, "Booking not found: {BookingId}", id);
                return NotFound(new { message = "Booking not found" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error changing booking status {BookingId}", id);
                return StatusCode(500, new { message = "Internal server error", error = ex.Message });
            }
        }

        [HttpPost("revisit")]
        [Authorize(Roles = "Doctor")]
        public async Task<ActionResult<BookingDto>> CreateRevisitBooking(RevisitBookingDto dto)
        {
            try
            {
                var doctorId = await GetDoctorIdFromUserIdAsync();
                if (doctorId == 0)
                {
                    return BadRequest(new { message = "Doctor not found" });
                }

                var booking = await _bookingService.CreateRevisitBookingAsync(doctorId, dto);
                return CreatedAtAction(nameof(GetBooking), new { id = booking.Id }, booking);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating revisit booking");
                return StatusCode(500, new { message = "Internal server error" });
            }
        }

        [HttpGet("available-slots")]
        [Authorize(Roles = "Patient")]
        public async Task<ActionResult<List<DateTime>>> GetAvailableSlots([FromQuery] string date)
        {
            try
            {
                _logger.LogInformation("GetAvailableSlots called with date: {Date}", date);
                
                // Parse the date string
                if (!DateTime.TryParse(date, out DateTime parsedDate))
                {
                    _logger.LogWarning("Failed to parse date: {Date}", date);
                    return BadRequest(new { message = "Invalid date format" });
                }

                _logger.LogInformation("Parsed date: {ParsedDate}", parsedDate);

                // Get the first available doctor (since we don't have doctor selection in frontend)
                var doctor = await _context.Doctors.FirstOrDefaultAsync();
                if (doctor == null)
                {
                    _logger.LogWarning("No doctor found in database");
                    return BadRequest(new { message = "No doctor found" });
                }

                _logger.LogInformation("Found doctor with ID: {DoctorId}", doctor.Id);

                var slots = await _bookingService.GetAvailableSlotsAsync(doctor.Id, parsedDate);
                _logger.LogInformation("Found {SlotCount} available slots", slots.Count);
                
                return Ok(slots);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting available slots");
                return StatusCode(500, new { message = "Internal server error" });
            }
        }

        private async Task<int> GetPatientIdFromUserIdAsync(string userId)
        {
            _logger.LogInformation("Looking for patient with userId: {UserId}", userId);
            var patient = await _context.Patients.FirstOrDefaultAsync(p => p.UserId == userId);
            _logger.LogInformation("Found patient: {PatientId} for userId: {UserId}", patient?.Id, userId);
            return patient?.Id ?? 0;
        }

        private async Task<int> GetDoctorIdFromUserIdAsync()
        {
            var userId = User.FindFirst("user_id")?.Value;
            if (string.IsNullOrEmpty(userId))
                return 0;
                
            var doctor = await _context.Doctors.FirstOrDefaultAsync(d => d.UserId == userId);
            return doctor?.Id ?? 0;
        }
    }
}

