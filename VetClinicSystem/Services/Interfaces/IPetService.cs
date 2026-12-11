using VetClinicSystem.Models.Entities;

namespace VetClinicSystem.Services.Interfaces;

public interface IPetService
{
    Task<List<Pet>> GetAllAsync();
    Task<List<Pet>> GetByOwnerIdAsync(string ownerId);
    Task<Pet?> GetByIdAsync(int id);
    Task<Pet?> GetByIdWithDetailsAsync(int id);
    Task<(bool Success, string? ErrorMessage)> CreateAsync(Pet pet);
    Task<(bool Success, string? ErrorMessage)> UpdateAsync(Pet pet);
    Task<(bool Success, string? ErrorMessage)> DeleteAsync(int id);
}
