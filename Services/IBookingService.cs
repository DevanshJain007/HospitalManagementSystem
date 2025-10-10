using Backend.DTOs;
using Backend.Models;

namespace Backend.Services
{
    public interface IBookingService

    {
        Task<BookingDto> CreateBookingAsync(int patientId, CreateBookingDto dto);
        Task<BookingDto> UpdateBookingAsync(int bookingId, int patientId, UpdateBookingDto dto);
        Task<bool> CancelBookingAsync(int bookingId, int patientId);
        Task<BookingDto> ChangeBookingStatusAsync(int bookingId, BookingStatus status);
        Task<List<BookingDto>> GetPatientBookingsAsync(int patientId, BookingFilterDto filter);
        Task<List<BookingDto>> GetDoctorBookingsAsync(int doctorId, BookingFilterDto filter);
        Task<List<BookingCalendarDto>> GetBookingsForCalendarAsync(int doctorId, BookingFilterDto filter);
        Task<BookingDto> GetBookingByIdAsync(int bookingId);
        Task<bool> IsSlotAvailableAsync(int doctorId, DateTime startDateTime, DateTime endDateTime, int? excludeBookingId = null);
        Task<List<DateTime>> GetAvailableSlotsAsync(int doctorId, DateTime date);
        Task<BookingDto> CreateRevisitBookingAsync(int doctorId, RevisitBookingDto dto);
        Task<bool> CanPatientBookAsync(int patientId);
        Task<bool> IsBookingEditableAsync(int bookingId, int patientId);
    }
}

