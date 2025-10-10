using Backend.Models;
using System.Net;
using System.Net.Mail;

namespace Backend.Services
{
    public class EmailService : IEmailService
    {
        private readonly IConfiguration _configuration;
        private readonly ILogger<EmailService> _logger;

        public EmailService(IConfiguration configuration, ILogger<EmailService> logger)
        {
            _configuration = configuration;
            _logger = logger;
        }

        public async Task SendBookingConfirmationEmailAsync(Booking booking)
        {
            try
            {
                var subject = "Booking Confirmed - Doctor Patient System";
                var body = $@"
                    <h2>Your appointment has been confirmed!</h2>
                    <p>Dear {booking.Patient.User.FullName},</p>
                    <p>Your appointment has been confirmed for:</p>
                    <ul>
                        <li><strong>Date & Time:</strong> {booking.StartDateTime:dddd, MMMM dd, yyyy 'at' h:mm tt}</li>
                        <li><strong>Duration:</strong> 1 hour</li>
                        <li><strong>Reason:</strong> {booking.Reason}</li>
                    </ul>
                    <p>Please arrive 15 minutes before your scheduled time.</p>
                    <p>If you need to reschedule or cancel, please contact us as soon as possible.</p>
                    <p>Best regards,<br>Doctor Patient System</p>";

                await SendEmailAsync(booking.Patient.User.Email, subject, body);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error sending booking confirmation email for booking {BookingId}", booking.Id);
            }
        }

        public async Task SendBookingCancellationEmailAsync(Booking booking)
        {
            try
            {
                var subject = "Booking Cancelled - Doctor Patient System";
                var body = $@"
                    <h2>Your appointment has been cancelled</h2>
                    <p>Dear {booking.Patient.User.FullName},</p>
                    <p>Your appointment scheduled for {booking.StartDateTime:dddd, MMMM dd, yyyy 'at' h:mm tt} has been cancelled.</p>
                    <p>If you need to reschedule, please book a new appointment through our system.</p>
                    <p>Best regards,<br>Doctor Patient System</p>";

                await SendEmailAsync(booking.Patient.User.Email, subject, body);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error sending booking cancellation email for booking {BookingId}", booking.Id);
            }
        }

        public async Task SendBookingRejectionEmailAsync(Booking booking)
        {
            try
            {
                var subject = "Booking Rejected - Doctor Patient System";
                var body = $@"
                    <h2>Your appointment request has been rejected</h2>
                    <p>Dear {booking.Patient.User.FullName},</p>
                    <p>Unfortunately, your appointment request for {booking.StartDateTime:dddd, MMMM dd, yyyy 'at' h:mm tt} has been rejected.</p>
                    <p>Please feel free to book another appointment at a different time.</p>
                    <p>Best regards,<br>Doctor Patient System</p>";

                await SendEmailAsync(booking.Patient.User.Email, subject, body);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error sending booking rejection email for booking {BookingId}", booking.Id);
            }
        }

        public async Task SendBookingCompletionEmailAsync(Booking booking)
        {
            try
            {
                var subject = "Appointment Completed - Doctor Patient System";
                var body = $@"
                    <h2>Your appointment has been completed</h2>
                    <p>Dear {booking.Patient.User.FullName},</p>
                    <p>Your appointment scheduled for {booking.StartDateTime:dddd, MMMM dd, yyyy 'at' h:mm tt} has been marked as completed.</p>
                    <p>Thank you for choosing our services. If you need any follow-up care, please don't hesitate to contact us.</p>
                    <p>Best regards,<br>Doctor Patient System</p>";

                await SendEmailAsync(booking.Patient.User.Email, subject, body);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error sending booking completion email for booking {BookingId}", booking.Id);
            }
        }

        public async Task SendPaymentConfirmationEmailAsync(Booking booking)
        {
            try
            {
                var subject = "Payment Confirmed - Doctor Patient System";
                var body = $@"
                    <h2>Payment confirmed for your appointment</h2>
                    <p>Dear {booking.Patient.User.FullName},</p>
                    <p>Your payment of ₹500 has been successfully processed for your appointment on {booking.StartDateTime:dddd, MMMM dd, yyyy 'at' h:mm tt}.</p>
                    <p>Your appointment is now confirmed. Please arrive 15 minutes before your scheduled time.</p>
                    <p>Best regards,<br>Doctor Patient System</p>";

                await SendEmailAsync(booking.Patient.User.Email, subject, body);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error sending payment confirmation email for booking {BookingId}", booking.Id);
            }
        }

        public async Task SendRefundConfirmationEmailAsync(Booking booking)
        {
            try
            {
                var subject = "Refund Processed - Doctor Patient System";
                var body = $@"
                    <h2>Refund processed for your cancelled appointment</h2>
                    <p>Dear {booking.Patient.User.FullName},</p>
                    <p>A refund of ₹500 has been processed for your cancelled appointment on {booking.StartDateTime:dddd, MMMM dd, yyyy 'at' h:mm tt}.</p>
                    <p>The refund will appear in your account within 5-7 business days.</p>
                    <p>Best regards,<br>Doctor Patient System</p>";

                await SendEmailAsync(booking.Patient.User.Email, subject, body);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error sending refund confirmation email for booking {BookingId}", booking.Id);
            }
        }

        private async Task SendEmailAsync(string toEmail, string subject, string body)
        {
            try
            {
                var emailSettings = _configuration.GetSection("EmailSettings");
                var smtpServer = emailSettings["SmtpServer"];
                var smtpPort = int.Parse(emailSettings["SmtpPort"]);
                var smtpUsername = emailSettings["SmtpUsername"];
                var smtpPassword = emailSettings["SmtpPassword"];
                var fromEmail = emailSettings["FromEmail"];
                var fromName = emailSettings["FromName"];

                using var client = new SmtpClient(smtpServer, smtpPort)
                {
                    Credentials = new NetworkCredential(smtpUsername, smtpPassword),
                    EnableSsl = true
                };

                using var message = new MailMessage
                {
                    From = new MailAddress(fromEmail, fromName),
                    Subject = subject,
                    Body = body,
                    IsBodyHtml = true
                };

                message.To.Add(toEmail);
                await client.SendMailAsync(message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error sending email to {Email}", toEmail);
                throw;
            }
        }
    }
}

