using Microsoft.EntityFrameworkCore;
using VetClinicSystem.Data;
using VetClinicSystem.Models.Entities;
using VetClinicSystem.Services.Interfaces;

namespace VetClinicSystem.Services.Implementations;

public class VaccinationService : IVaccinationService
{
    private readonly AppDbContext _context;

    public VaccinationService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<List<Vaccination>> GetByPetIdAsync(int petId)
    {
        return await _context.Vaccinations
            .Include(v => v.Pet)
            .Where(v => v.PetId == petId)
            .OrderByDescending(v => v.DateAdministered)
            .ToListAsync();
    }

    public async Task<List<Vaccination>> GetByPetNameForOwnerAsync(string ownerId, string petName)
    {
        var normalized = petName.Trim().ToLower();
        return await _context.Vaccinations
            .Include(v => v.Pet)
            .Where(v => v.Pet.OwnerId == ownerId && v.Pet.Name.ToLower() == normalized)
            .OrderByDescending(v => v.DateAdministered)
            .ToListAsync();
    }

    public async Task<Vaccination?> GetByIdAsync(int id)
    {
        return await _context.Vaccinations
            .Include(v => v.Pet)
            .FirstOrDefaultAsync(v => v.Id == id);
    }

    public async Task<(bool Success, string? ErrorMessage)> CreateAsync(Vaccination vaccination)
    {
        var petExists = await _context.Pets.AnyAsync(p => p.Id == vaccination.PetId);
        if (!petExists)
        {
            return (false, "Evcil hayvan bulunamadı.");
        }

        if (vaccination.NextDueDate.HasValue && vaccination.NextDueDate.Value < vaccination.DateAdministered)
        {
            return (false, "Bir sonraki doz tarihi, aşının yapıldığı tarihten önce olamaz.");
        }

        _context.Vaccinations.Add(vaccination);
        await _context.SaveChangesAsync();
        return (true, null);
    }

    public async Task<(bool Success, string? ErrorMessage)> UpdateAsync(Vaccination vaccination)
    {
        var existing = await _context.Vaccinations.FindAsync(vaccination.Id);
        if (existing is null)
        {
            return (false, "Aşı kaydı bulunamadı.");
        }

        if (vaccination.NextDueDate.HasValue && vaccination.NextDueDate.Value < vaccination.DateAdministered)
        {
            return (false, "Bir sonraki doz tarihi, aşının yapıldığı tarihten önce olamaz.");
        }

        existing.VaccineName = vaccination.VaccineName;
        existing.DateAdministered = vaccination.DateAdministered;
        existing.NextDueDate = vaccination.NextDueDate;
        existing.Notes = vaccination.Notes;

        await _context.SaveChangesAsync();
        return (true, null);
    }

    public async Task<(bool Success, string? ErrorMessage)> DeleteAsync(int id)
    {
        var existing = await _context.Vaccinations.FindAsync(id);
        if (existing is null)
        {
            return (false, "Aşı kaydı bulunamadı.");
        }

        _context.Vaccinations.Remove(existing);
        await _context.SaveChangesAsync();
        return (true, null);
    }
}
