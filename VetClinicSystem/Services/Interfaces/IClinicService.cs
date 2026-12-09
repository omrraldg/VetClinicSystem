using VetClinicSystem.Models.Entities;

namespace VetClinicSystem.Services.Interfaces;

public interface IClinicService
{
    Task<List<Clinic>> GetAllAsync();
    Task<Clinic?> GetByIdAsync(int id);
    Task<Clinic?> GetByIdWithDetailsAsync(int id);
    Task<(bool Success, string? ErrorMessage)> CreateAsync(Clinic clinic);
    Task<(bool Success, string? ErrorMessage)> UpdateAsync(Clinic clinic);
    Task<(bool Success, string? ErrorMessage)> DeleteAsync(int id);
}
