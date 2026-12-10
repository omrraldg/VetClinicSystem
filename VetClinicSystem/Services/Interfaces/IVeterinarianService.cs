using VetClinicSystem.Models.Entities;

namespace VetClinicSystem.Services.Interfaces;

public interface IVeterinarianService
{
    Task<List<Veterinarian>> GetAllAsync(int? clinicId = null);
    Task<Veterinarian?> GetByIdAsync(int id);
    Task<Veterinarian?> GetByUserIdAsync(string userId);
    Task<(bool Success, string? ErrorMessage)> CreateAsync(
        string fullName,
        string email,
        string password,
        string specialization,
        string? bio,
        int clinicId,
        List<int> serviceIds);
    Task<(bool Success, string? ErrorMessage)> UpdateAsync(
        int id,
        string fullName,
        string specialization,
        string? bio,
        int clinicId,
        List<int> serviceIds);
    Task<(bool Success, string? ErrorMessage)> DeleteAsync(int id);
    Task<(bool Success, string? ErrorMessage)> AddAvailabilityAsync(
        int veterinarianId,
        DayOfWeek dayOfWeek,
        TimeOnly startTime,
        TimeOnly endTime);
    Task<(bool Success, string? ErrorMessage)> DeleteAvailabilityAsync(int availabilityId, int veterinarianId);
}
