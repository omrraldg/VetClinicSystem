using Microsoft.EntityFrameworkCore;
using VetClinicSystem.Data;
using VetClinicSystem.Models.Entities;
using VetClinicSystem.Services.Interfaces;

namespace VetClinicSystem.Services.Implementations;

public class ClinicService : IClinicService
{
    private readonly AppDbContext _context;

    public ClinicService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<List<Clinic>> GetAllAsync()
    {
        return await _context.Clinics
            .Include(c => c.Services)
            .Include(c => c.Veterinarians)
            .OrderBy(c => c.Name)
            .ToListAsync();
    }

    public async Task<Clinic?> GetByIdAsync(int id)
    {
        return await _context.Clinics.FindAsync(id);
    }

    public async Task<Clinic?> GetByIdWithDetailsAsync(int id)
    {
        return await _context.Clinics
            .Include(c => c.Services)
            .Include(c => c.Veterinarians)
            .FirstOrDefaultAsync(c => c.Id == id);
    }

    public async Task<(bool Success, string? ErrorMessage)> CreateAsync(Clinic clinic)
    {
        if (clinic.ClosingTime <= clinic.OpeningTime)
        {
            return (false, "Kapanış saati, açılış saatinden sonra olmalıdır.");
        }

        _context.Clinics.Add(clinic);
        await _context.SaveChangesAsync();
        return (true, null);
    }

    public async Task<(bool Success, string? ErrorMessage)> UpdateAsync(Clinic clinic)
    {
        if (clinic.ClosingTime <= clinic.OpeningTime)
        {
            return (false, "Kapanış saati, açılış saatinden sonra olmalıdır.");
        }

        var existing = await _context.Clinics.FindAsync(clinic.Id);
        if (existing is null)
        {
            return (false, "Klinik bulunamadı.");
        }

        existing.Name = clinic.Name;
        existing.Address = clinic.Address;
        existing.PhoneNumber = clinic.PhoneNumber;
        existing.OpeningTime = clinic.OpeningTime;
        existing.ClosingTime = clinic.ClosingTime;

        await _context.SaveChangesAsync();
        return (true, null);
    }

    public async Task<(bool Success, string? ErrorMessage)> DeleteAsync(int id)
    {
        var clinic = await _context.Clinics
            .Include(c => c.Services)
            .Include(c => c.Veterinarians)
            .FirstOrDefaultAsync(c => c.Id == id);

        if (clinic is null)
        {
            return (false, "Klinik bulunamadı.");
        }

        if (clinic.Services.Any() || clinic.Veterinarians.Any())
        {
            return (false, "Bu kliniğe bağlı hizmetler veya veteriner hekimler bulunduğu için silinemez. Önce bağlı kayıtları kaldırın.");
        }

        _context.Clinics.Remove(clinic);
        await _context.SaveChangesAsync();
        return (true, null);
    }
}
