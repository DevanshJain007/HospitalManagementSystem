using Backend.DTOs;

namespace Backend.Services
{
    public interface IPatientService
    {
        Task<List<PatientListDto>> GetAllPatientsAsync();
        Task<PatientDetailDto> GetPatientByIdAsync(int patientId);
        Task<PatientDetailDto> UpdatePatientAsync(int patientId, UpdatePatientDto dto);
        Task<bool> BlockPatientAsync(int patientId, bool isBlocked);
        Task<bool> CheckEmailExistsAsync(string email);
        Task<bool> CheckPhoneExistsAsync(string countryCode, string phoneNumber);
        Task<PatientDetailDto> GetPatientByUserIdAsync(string userId);
    }
}

