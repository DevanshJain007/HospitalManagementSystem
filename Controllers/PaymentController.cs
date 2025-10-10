using Backend.DTOs;
using Backend.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class PaymentController : ControllerBase
    {
        private readonly IPaymentService _paymentService;
        private readonly ILogger<PaymentController> _logger;

        public PaymentController(IPaymentService paymentService, ILogger<PaymentController> logger)
        {
            _paymentService = paymentService;
            _logger = logger;
        }

        [HttpPost("create-intent")]
        [Authorize(Roles = "Patient")]
        public async Task<ActionResult<PaymentIntentDto>> CreatePaymentIntent(CreatePaymentDto dto)
        {
            try
            {
                var paymentIntent = await _paymentService.CreatePaymentIntentAsync(dto);
                return Ok(paymentIntent);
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
                _logger.LogError(ex, "Error creating payment intent");
                return StatusCode(500, new { message = "Internal server error" });
            }
        }

        [HttpPost("confirm")]
        [Authorize(Roles = "Patient")]
        public async Task<ActionResult<PaymentDto>> ConfirmPayment(ConfirmPaymentDto dto)
        {
            try
            {
                var payment = await _paymentService.ConfirmPaymentAsync(dto);
                return Ok(payment);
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
                _logger.LogError(ex, "Error confirming payment");
                return StatusCode(500, new { message = "Internal server error" });
            }
        }

        [HttpPost("refund")]
        [Authorize(Roles = "Doctor")]
        public async Task<ActionResult<RefundResponseDto>> RefundPayment(RefundPaymentDto dto)
        {
            try
            {
                var refund = await _paymentService.RefundPaymentAsync(dto);
                return Ok(refund);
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
                _logger.LogError(ex, "Error refunding payment");
                return StatusCode(500, new { message = "Internal server error" });
            }
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<PaymentDto>> GetPayment(int id)
        {
            try
            {
                var payment = await _paymentService.GetPaymentByIdAsync(id);
                return Ok(payment);
            }
            catch (ArgumentException)
            {
                return NotFound(new { message = "Payment not found" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting payment {PaymentId}", id);
                return StatusCode(500, new { message = "Internal server error" });
            }
        }

        [HttpGet("booking/{bookingId}")]
        public async Task<ActionResult<List<PaymentDto>>> GetPaymentsByBooking(int bookingId)
        {
            try
            {
                var payments = await _paymentService.GetPaymentsByBookingIdAsync(bookingId);
                return Ok(payments);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting payments for booking {BookingId}", bookingId);
                return StatusCode(500, new { message = "Internal server error" });
            }
        }
    }
}

