using Microsoft.EntityFrameworkCore;
using VetClinicSystem.Data;
using VetClinicSystem.Models.Entities;
using VetClinicSystem.Services.Interfaces;

namespace VetClinicSystem.Services.Implementations;

public class PetService : IPetService
{
    private readonly AppDbContext _context;

    public PetService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<List<Pet>> GetAllAsync()
    {
        return await _context.Pets
            .Include(p => p.Owner)
            .Include(p => p.Vaccinations)
            .OrderBy(p => p.Name)
            .ToListAsync();
    }

    public async Task<List<Pet>> GetByOwnerIdAsync(string ownerId)
    {
        return await _context.Pets
            .Include(p => p.Vaccinations)
            .Where(p => p.OwnerId == ownerId)
            .OrderBy(p => p.Name)
            .ToListAsync();
    }

    public async Task<Pet?> GetByIdAsync(int id)
    {
        return await _context.Pets
            .Include(p => p.Owner)
            .FirstOrDefaultAsync(p => p.Id == id);
    }

    public async Task<Pet?> GetByIdWithDetailsAsync(int id)
    {
        return await _context.Pets
            .Include(p => p.Owner)
            .Include(p => p.Vaccinations)
            .Include(p => p.Appointments)
                .ThenInclude(a => a.Service)
            .Include(p => p.Appointments)
                .ThenInclude(a => a.Veterinarian)
            .FirstOrDefaultAsync(p => p.Id == id);
    }

    public async Task<(bool Success, string? ErrorMessage)> CreateAsync(Pet pet)
    {
        if (pet.DateOfBirth > DateOnly.FromDateTime(DateTime.Today))
        {
            return (false, "Doğum tarihi bugünden ileri bir tarih olamaz.");
        }

        _context.Pets.Add(pet);
        await _context.SaveChangesAsync();
        return (true, null);
    }

    public async Task<(bool Success, string? ErrorMessage)> UpdateAsync(Pet pet)
    {
        if (pet.DateOfBirth > DateOnly.FromDateTime(DateTime.Today))
        {
            return (false, "Doğum tarihi bugünden ileri bir tarih olamaz.");
        }

        var existing = await _context.Pets.FindAsync(pet.Id);
        if (existing is null)
        {
            return (false, "Evcil hayvan bulunamadı.");
        }

        existing.Name = pet.Name;
        existing.Species = pet.Species;
        existing.Breed = pet.Breed;
        existing.DateOfBirth = pet.DateOfBirth;
        existing.WeightKg = pet.WeightKg;
        if (!string.IsNullOrEmpty(pet.PhotoUrl))
        {
            existing.PhotoUrl = pet.PhotoUrl;
        }

        await _context.SaveChangesAsync();
        return (true, null);
    }

    public async Task<(bool Success, string? ErrorMessage)> DeleteAsync(int id)
    {
        var pet = await _context.Pets
            .Include(p => p.Appointments)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (pet is null)
        {
            return (false, "Evcil hayvan bulunamadı.");
        }

        if (pet.Appointments.Any())
        {
            return (false, "Bu evcil hayvana ait randevu kayıtları bulunduğu için silinemez.");
        }

        _context.Pets.Remove(pet);
        await _context.SaveChangesAsync();
        return (true, null);
    }
}
