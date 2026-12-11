using VetClinicSystem.Models.Entities;

namespace VetClinicSystem.Services.Interfaces;

public interface IVaccinationService
{
    Task<List<Vaccination>> GetByPetIdAsync(int petId);
    Task<List<Vaccination>> GetByPetNameForOwnerAsync(string ownerId, string petName);
    Task<Vaccination?> GetByIdAsync(int id);
    Task<(bool Success, string? ErrorMessage)> CreateAsync(Vaccination vaccination);
    Task<(bool Success, string? ErrorMessage)> UpdateAsync(Vaccination vaccination);
    Task<(bool Success, string? ErrorMessage)> DeleteAsync(int id);
}
