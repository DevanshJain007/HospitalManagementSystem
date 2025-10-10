using Backend.DTOs;
using Backend.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "Doctor")]
    public class PatientController : ControllerBase
    {
        private readonly IPatientService _patientService;
        private readonly ILogger<PatientController> _logger;

        public PatientController(IPatientService patientService, ILogger<PatientController> logger)
        {
            _patientService = patientService;
            _logger = logger;
        }

        [HttpGet]
        public async Task<ActionResult<List<PatientListDto>>> GetAllPatients()
        {
            try
            {
                var patients = await _patientService.GetAllPatientsAsync();
                return Ok(patients);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting all patients");
                return StatusCode(500, new { message = "Internal server error" });
            }
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<PatientDetailDto>> GetPatient(int id)
        {
            try
            {
                var patient = await _patientService.GetPatientByIdAsync(id);
                return Ok(patient);
            }
            catch (ArgumentException)
            {
                return NotFound(new { message = "Patient not found" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting patient {PatientId}", id);
                return StatusCode(500, new { message = "Internal server error" });
            }
        }

        [HttpPut("{id}/block")]
        public async Task<ActionResult> BlockPatient(int id, BlockPatientDto dto)
        {
            try
            {
                if (id != dto.PatientId)
                {
                    return BadRequest(new { message = "Patient ID mismatch" });
                }

                var success = await _patientService.BlockPatientAsync(id, dto.IsBlocked);
                if (!success)
                {
                    return NotFound(new { message = "Patient not found" });
                }

                var action = dto.IsBlocked ? "blocked" : "unblocked";
                return Ok(new { message = $"Patient {action} successfully" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error blocking/unblocking patient {PatientId}", id);
                return StatusCode(500, new { message = "Internal server error" });
            }
        }
    }
}

