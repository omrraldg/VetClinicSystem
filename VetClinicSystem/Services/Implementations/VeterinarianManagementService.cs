using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetClinicSystem.Data;
using VetClinicSystem.Models.Entities;
using VetClinicSystem.Services.Interfaces;

namespace VetClinicSystem.Services.Implementations;

public class VeterinarianManagementService : IVeterinarianService
{
    private readonly AppDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public VeterinarianManagementService(AppDbContext context, UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    public async Task<List<Veterinarian>> GetAllAsync(int? clinicId = null)
    {
        var query = _context.Veterinarians
            .Include(v => v.Clinic)
            .Include(v => v.User)
            .Include(v => v.VeterinarianServices)
                .ThenInclude(vs => vs.Service)
            .Include(v => v.Availabilities)
            .AsQueryable();

        if (clinicId.HasValue)
        {
            query = query.Where(v => v.ClinicId == clinicId.Value);
        }

        return await query
            .OrderBy(v => v.Clinic.Name)
            .ThenBy(v => v.FullName)
            .ToListAsync();
    }

    public async Task<Veterinarian?> GetByIdAsync(int id)
    {
        return await _context.Veterinarians
            .Include(v => v.Clinic)
            .Include(v => v.User)
            .Include(v => v.VeterinarianServices)
                .ThenInclude(vs => vs.Service)
            .Include(v => v.Availabilities)
            .FirstOrDefaultAsync(v => v.Id == id);
    }

    public async Task<Veterinarian?> GetByUserIdAsync(string userId)
    {
        return await _context.Veterinarians
            .Include(v => v.Clinic)
            .Include(v => v.Availabilities)
            .FirstOrDefaultAsync(v => v.UserId == userId);
    }

    public async Task<(bool Success, string? ErrorMessage)> CreateAsync(
        string fullName,
        string email,
        string password,
        string specialization,
        string? bio,
        int clinicId,
        List<int> serviceIds)
    {
        var clinicExists = await _context.Clinics.AnyAsync(c => c.Id == clinicId);
        if (!clinicExists)
        {
            return (false, "Seçilen klinik bulunamadı.");
        }

        var validServiceIds = await _context.Services
            .Where(s => s.ClinicId == clinicId && serviceIds.Contains(s.Id))
            .Select(s => s.Id)
            .ToListAsync();

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            FullName = fullName,
            EmailConfirmed = true
        };

        var userResult = await _userManager.CreateAsync(user, password);
        if (!userResult.Succeeded)
        {
            var errors = string.Join(" ", userResult.Errors.Select(e => e.Description));
            return (false, $"Kullanıcı hesabı oluşturulamadı: {errors}");
        }

        await _userManager.AddToRoleAsync(user, AppRoles.Veteriner);

        var vet = new Veterinarian
        {
            FullName = fullName,
            Specialization = specialization,
            Bio = bio,
            ClinicId = clinicId,
            UserId = user.Id,
            VeterinarianServices = validServiceIds
                .Select(sid => new VeterinarianService { ServiceId = sid })
                .ToList()
        };

        _context.Veterinarians.Add(vet);
        await _context.SaveChangesAsync();

        return (true, null);
    }

    public async Task<(bool Success, string? ErrorMessage)> UpdateAsync(
        int id,
        string fullName,
        string specialization,
        string? bio,
        int clinicId,
        List<int> serviceIds)
    {
        var vet = await _context.Veterinarians
            .Include(v => v.User)
            .Include(v => v.VeterinarianServices)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (vet is null)
        {
            return (false, "Veteriner hekim bulunamadı.");
        }

        var clinicExists = await _context.Clinics.AnyAsync(c => c.Id == clinicId);
        if (!clinicExists)
        {
            return (false, "Seçilen klinik bulunamadı.");
        }

        vet.FullName = fullName;
        vet.Specialization = specialization;
        vet.Bio = bio;
        vet.ClinicId = clinicId;

        if (vet.User is not null)
        {
            vet.User.FullName = fullName;
        }

        var validServiceIds = await _context.Services
            .Where(s => s.ClinicId == clinicId && serviceIds.Contains(s.Id))
            .Select(s => s.Id)
            .ToListAsync();

        _context.VeterinarianServices.RemoveRange(vet.VeterinarianServices);
        foreach (var sid in validServiceIds)
        {
            vet.VeterinarianServices.Add(new VeterinarianService
            {
                VeterinarianId = vet.Id,
                ServiceId = sid
            });
        }

        await _context.SaveChangesAsync();
        return (true, null);
    }

    public async Task<(bool Success, string? ErrorMessage)> DeleteAsync(int id)
    {
        var vet = await _context.Veterinarians
            .Include(v => v.Appointments)
            .Include(v => v.User)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (vet is null)
        {
            return (false, "Veteriner hekim bulunamadı.");
        }

        if (vet.Appointments.Any())
        {
            return (false, "Bu hekime ait randevu kayıtları bulunduğu için silinemez.");
        }

        var user = vet.User;
        _context.Veterinarians.Remove(vet);
        await _context.SaveChangesAsync();

        if (user is not null)
        {
            await _userManager.DeleteAsync(user);
        }

        return (true, null);
    }

    public async Task<(bool Success, string? ErrorMessage)> AddAvailabilityAsync(
        int veterinarianId,
        DayOfWeek dayOfWeek,
        TimeOnly startTime,
        TimeOnly endTime)
    {
        if (endTime <= startTime)
        {
            return (false, "Bitiş saati, başlangıç saatinden sonra olmalıdır.");
        }

        var vet = await _context.Veterinarians
            .Include(v => v.Clinic)
            .Include(v => v.Availabilities)
            .FirstOrDefaultAsync(v => v.Id == veterinarianId);

        if (vet is null)
        {
            return (false, "Veteriner hekim bulunamadı.");
        }

        if (startTime < vet.Clinic.OpeningTime || endTime > vet.Clinic.ClosingTime)
        {
            return (false, $"Müsaitlik saatleri kliniğin çalışma saatleri ({vet.Clinic.OpeningTime:HH:mm} - {vet.Clinic.ClosingTime:HH:mm}) içinde olmalıdır.");
        }

        bool hasOverlap = vet.Availabilities.Any(a =>
            a.DayOfWeek == dayOfWeek &&
            startTime < a.EndTime &&
            endTime > a.StartTime);

        if (hasOverlap)
        {
            return (false, "Bu gün için girilen saat aralığı mevcut bir müsaitlik dilimiyle çakışıyor.");
        }

        _context.VeterinarianAvailabilities.Add(new VeterinarianAvailability
        {
            VeterinarianId = veterinarianId,
            DayOfWeek = dayOfWeek,
            StartTime = startTime,
            EndTime = endTime
        });

        await _context.SaveChangesAsync();
        return (true, null);
    }

    public async Task<(bool Success, string? ErrorMessage)> DeleteAvailabilityAsync(int availabilityId, int veterinarianId)
    {
        var slot = await _context.VeterinarianAvailabilities
            .FirstOrDefaultAsync(a => a.Id == availabilityId && a.VeterinarianId == veterinarianId);

        if (slot is null)
        {
            return (false, "Müsaitlik kaydı bulunamadı.");
        }

        _context.VeterinarianAvailabilities.Remove(slot);
        await _context.SaveChangesAsync();
        return (true, null);
    }
}
