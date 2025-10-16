using Backend.DTOs;
using Backend.Helpers;
using Backend.Models;
using Backend.Services;
using DoctorPatientSystem.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Backend.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly JwtTokenGenrator _jwtGenerator;
        private readonly AppDbContext _context;
        private readonly IPatientService _patientService;
        private readonly ILogger<AuthController> _logger;

        public AuthController(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            JwtTokenGenrator jwtGenerator,
            AppDbContext context,
            IPatientService patientService,
            ILogger<AuthController> logger)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _jwtGenerator = jwtGenerator;
            _context = context;
            _patientService = patientService;
            _logger = logger;
        }

        [HttpPost("register")]
        public async Task<ActionResult<AuthResponseDto>> Register([FromForm] RegisterPatientDto dto)
        {
            try
            {
                // Check if email already exists
                if (await _patientService.CheckEmailExistsAsync(dto.Email))
                {
                    return BadRequest(new { message = "Email already exists" });
                }

                // Check if phone already exists
                if (await _patientService.CheckPhoneExistsAsync(dto.CountryCode, dto.PhoneNumber))
                {
                    return BadRequest(new { message = "Phone number already exists" });
                }

                // Create user
                var user = new ApplicationUser
                {
                    UserName = dto.Email,
                    Email = dto.Email,
                    FullName = $"{dto.FirstName} {dto.LastName}"
                };

                var result = await _userManager.CreateAsync(user, dto.Password);
                if (!result.Succeeded)
                {
                    return BadRequest(new { message = "Registration failed", errors = result.Errors });
                }

                // Add to Patient role
                await _userManager.AddToRoleAsync(user, "Patient");

                // Create patient record
                var patient = new Patient
                {
                    UserId = user.Id,
                    DateOfBirth = dto.DateOfBirth,
                    Gender = dto.Gender,
                    CountryCode = dto.CountryCode,
                    PhoneNumber = dto.PhoneNumber,
                    IllnessHistory = dto.IllnessHistory
                };

                // Handle photo upload
                if (dto.Picture != null)
                {
                    var photoUrl = await SavePatientPhotoAsync(dto.Picture, user.Id);
                    patient.PhotoUrl = photoUrl;
                }

                _context.Patients.Add(patient);
                await _context.SaveChangesAsync();

                // Generate token
                var roles = await _userManager.GetRolesAsync(user);
                var token = _jwtGenerator.GenerateToken(user, roles);

                return Ok(new AuthResponseDto
                {
                    Token = token,
                    Email = user.Email,
                    Role = "Patient",
                    UserId = user.Id,
                    PictureUrl = patient.PhotoUrl
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during patient registration");
                return StatusCode(500, new { message = "Internal server error" });
            }
        }

        [HttpPost("login")]
        public async Task<ActionResult<AuthResponseDto>> Login(LoginDto dto)
        {
            try
            {
                ApplicationUser user = null;

                // Try to find user by email or phone
                if (dto.Identifier.Contains("@"))
                {
                    // Login by email
                    user = await _userManager.FindByEmailAsync(dto.Identifier);
                }
                else
                {
                    // Login by phone number
                    var patient = await _context.Patients
                        .Include(p => p.User)
                        .FirstOrDefaultAsync(p => $"{p.CountryCode}{p.PhoneNumber}" == dto.Identifier);

                    user = patient?.User;
                }

                if (user == null)
                {
                    return BadRequest(new { message = "Invalid credentials" });
                }

                // Check if user is blocked
                if (user.IsBlocked)
                {
                    return BadRequest(new { message = "Account is blocked" });
                }

                // Verify password
                var result = await _signInManager.CheckPasswordSignInAsync(user, dto.Password, false);
                if (!result.Succeeded)
                {
                    return BadRequest(new { message = "Invalid credentials" });
                }

                // Get user roles
                var roles = await _userManager.GetRolesAsync(user);
                var token = _jwtGenerator.GenerateToken(user, roles);

                // Get patient photo if user is a patient
                string photoUrl = null;
                if (roles.Contains("Patient"))
                {
                    var patient = await _context.Patients.FirstOrDefaultAsync(p => p.UserId == user.Id);
                    photoUrl = patient?.PhotoUrl;
                }

                return Ok(new AuthResponseDto
                {
                    Token = token,
                    Email = user.Email,
                    Role = roles.FirstOrDefault(),
                    UserId = user.Id,
                    PictureUrl = photoUrl
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during login");
                return StatusCode(500, new { message = "Internal server error" });
            }
        }

        [HttpGet("check-email")]
        public async Task<ActionResult<ExistsResponseDto>> CheckEmailExists([FromQuery] string email)
        {
            var exists = await _patientService.CheckEmailExistsAsync(email);
            return Ok(new ExistsResponseDto { Exists = exists });
        }

        [HttpGet("check-phone")]
        public async Task<ActionResult<ExistsResponseDto>> CheckPhoneExists([FromQuery] string countryCode, [FromQuery] string phoneNumber)
        {
            var exists = await _patientService.CheckPhoneExistsAsync(countryCode, phoneNumber);
            return Ok(new ExistsResponseDto { Exists = exists });
        }

        [HttpGet("profile")]
        [Authorize]
        public async Task<ActionResult<PatientDetailDto>> GetProfile()
        {
            try
            {
                var userId = User.FindFirst("user_id")?.Value;
                if (string.IsNullOrEmpty(userId))
                {
                    return Unauthorized();
                }

                var patient = await _patientService.GetPatientByUserIdAsync(userId);
                return Ok(patient);
            }
            catch (ArgumentException)
            {
                return NotFound(new { message = "Patient profile not found" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting patient profile");
                return StatusCode(500, new { message = "Internal server error" });
            }
        }

        [HttpPut("profile")]
        [Authorize]
        public async Task<ActionResult<PatientDetailDto>> UpdateProfile([FromForm] UpdatePatientDto dto)
        {
            try
            {
                var userId = User.FindFirst("user_id")?.Value;
                if (string.IsNullOrEmpty(userId))
                {
                    return Unauthorized();
                }

                var patient = await _context.Patients.FirstOrDefaultAsync(p => p.UserId == userId);
                if (patient == null)
                {
                    return NotFound(new { message = "Patient not found" });
                }

                var updatedPatient = await _patientService.UpdatePatientAsync(patient.Id, dto);
                return Ok(updatedPatient);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating patient profile");
                return StatusCode(500, new { message = "Internal server error" });
            }
        }

        private async Task<string> SavePatientPhotoAsync(IFormFile photo, string userId)
        {
            var uploadsFolder = Path.Combine("wwwroot", "uploads", "patients");
            Directory.CreateDirectory(uploadsFolder);

            var fileName = $"patient_{userId}_{DateTime.Now:yyyyMMddHHmmss}{Path.GetExtension(photo.FileName)}";
            var filePath = Path.Combine(uploadsFolder, fileName);

            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await photo.CopyToAsync(stream);
            }

            return $"/uploads/patients/{fileName}";
        }
    }
}

