using VetClinicSystem.Models.Entities;

namespace VetClinicSystem.Services.Interfaces;

public interface IServiceCatalogService
{
    Task<List<Service>> GetAllAsync(int? clinicId = null);
    Task<Service?> GetByIdAsync(int id);
    Task<(bool Success, string? ErrorMessage)> CreateAsync(Service service);
    Task<(bool Success, string? ErrorMessage)> UpdateAsync(Service service);
    Task<(bool Success, string? ErrorMessage)> DeleteAsync(int id);
}
