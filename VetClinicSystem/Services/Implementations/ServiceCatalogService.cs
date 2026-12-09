using Microsoft.EntityFrameworkCore;
using VetClinicSystem.Data;
using VetClinicSystem.Models.Entities;
using VetClinicSystem.Services.Interfaces;

namespace VetClinicSystem.Services.Implementations;

public class ServiceCatalogService : IServiceCatalogService
{
    private readonly AppDbContext _context;

    public ServiceCatalogService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<List<Service>> GetAllAsync(int? clinicId = null)
    {
        var query = _context.Services
            .Include(s => s.Clinic)
            .AsQueryable();

        if (clinicId.HasValue)
        {
            query = query.Where(s => s.ClinicId == clinicId.Value);
        }

        return await query
            .OrderBy(s => s.Clinic.Name)
            .ThenBy(s => s.Name)
            .ToListAsync();
    }

    public async Task<Service?> GetByIdAsync(int id)
    {
        return await _context.Services
            .Include(s => s.Clinic)
            .FirstOrDefaultAsync(s => s.Id == id);
    }

    public async Task<(bool Success, string? ErrorMessage)> CreateAsync(Service service)
    {
        var clinicExists = await _context.Clinics.AnyAsync(c => c.Id == service.ClinicId);
        if (!clinicExists)
        {
            return (false, "Seçilen klinik bulunamadı.");
        }

        _context.Services.Add(service);
        await _context.SaveChangesAsync();
        return (true, null);
    }

    public async Task<(bool Success, string? ErrorMessage)> UpdateAsync(Service service)
    {
        var existing = await _context.Services.FindAsync(service.Id);
        if (existing is null)
        {
            return (false, "Hizmet bulunamadı.");
        }

        var clinicExists = await _context.Clinics.AnyAsync(c => c.Id == service.ClinicId);
        if (!clinicExists)
        {
            return (false, "Seçilen klinik bulunamadı.");
        }

        existing.Name = service.Name;
        existing.Description = service.Description;
        existing.DurationMinutes = service.DurationMinutes;
        existing.Price = service.Price;
        existing.ClinicId = service.ClinicId;

        await _context.SaveChangesAsync();
        return (true, null);
    }

    public async Task<(bool Success, string? ErrorMessage)> DeleteAsync(int id)
    {
        var service = await _context.Services
            .Include(s => s.Appointments)
            .FirstOrDefaultAsync(s => s.Id == id);

        if (service is null)
        {
            return (false, "Hizmet bulunamadı.");
        }

        if (service.Appointments.Any())
        {
            return (false, "Bu hizmete ait randevu kayıtları bulunduğu için silinemez.");
        }

        _context.Services.Remove(service);
        await _context.SaveChangesAsync();
        return (true, null);
    }
}
