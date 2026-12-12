using Microsoft.EntityFrameworkCore;
using VetClinicSystem.Data;
using VetClinicSystem.Models.Entities;
using VetClinicSystem.Models.Enums;
using VetClinicSystem.Services.Interfaces;

namespace VetClinicSystem.Services.Implementations;

public class AppointmentService : IAppointmentService
{
    private readonly AppDbContext _context;

    public AppointmentService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<List<Appointment>> GetAllAsync(AppointmentStatus? status = null)
    {
        var query = BaseQuery();
        if (status.HasValue)
        {
            query = query.Where(a => a.Status == status.Value);
        }

        return await query
            .OrderByDescending(a => a.AppointmentDate)
            .ThenByDescending(a => a.StartTime)
            .ToListAsync();
    }

    public async Task<List<Appointment>> GetByOwnerIdAsync(string ownerId)
    {
        return await BaseQuery()
            .Where(a => a.Pet.OwnerId == ownerId)
            .OrderByDescending(a => a.AppointmentDate)
            .ThenByDescending(a => a.StartTime)
            .ToListAsync();
    }

    public async Task<List<Appointment>> GetByVeterinarianUserIdAsync(string vetUserId)
    {
        return await BaseQuery()
            .Where(a => a.Veterinarian.UserId == vetUserId)
            .OrderByDescending(a => a.AppointmentDate)
            .ThenByDescending(a => a.StartTime)
            .ToListAsync();
    }

    public async Task<Appointment?> GetByIdAsync(int id)
    {
        return await BaseQuery().FirstOrDefaultAsync(a => a.Id == id);
    }

    public async Task<List<VetAvailableSlots>> GetAvailableSlotsAsync(int serviceId, DateOnly date)
    {
        var service = await _context.Services.FindAsync(serviceId);
        if (service is null)
        {
            return new List<VetAvailableSlots>();
        }

        var dayOfWeek = date.DayOfWeek;
        var now = DateTime.Now;
        var today = DateOnly.FromDateTime(now);
        var currentTime = TimeOnly.FromDateTime(now);

        // Bu hizmeti verebilen veterinerleri, müsaitliklerini ve o günkü aktif randevularını getir
        var vets = await _context.Veterinarians
            .Include(v => v.Clinic)
            .Include(v => v.Availabilities.Where(av => av.DayOfWeek == dayOfWeek))
            .Include(v => v.Appointments.Where(ap =>
                ap.AppointmentDate == date &&
                ap.Status != AppointmentStatus.Rejected &&
                ap.Status != AppointmentStatus.Cancelled))
            .Where(v => v.VeterinarianServices.Any(vs => vs.ServiceId == serviceId))
            .OrderBy(v => v.FullName)
            .ToListAsync();

        var results = new List<VetAvailableSlots>();

        foreach (var vet in vets)
        {
            var freeSlots = new List<TimeOnly>();

            foreach (var avail in vet.Availabilities.OrderBy(a => a.StartTime))
            {
                var cursor = avail.StartTime;
                while (cursor.AddMinutes(service.DurationMinutes) <= avail.EndTime)
                {
                    var slotEnd = cursor.AddMinutes(service.DurationMinutes);

                    // Gece yarısı taşmasını önle
                    if (slotEnd <= cursor)
                    {
                        break;
                    }

                    bool isPast = date < today || (date == today && cursor <= currentTime);
                    bool hasConflict = vet.Appointments.Any(ap =>
                        cursor < ap.EndTime && slotEnd > ap.StartTime);

                    if (!isPast && !hasConflict)
                    {
                        freeSlots.Add(cursor);
                    }

                    // 30 dakikalık aralıklarla bir sonraki uygun başlangıç saatine geç
                    var next = cursor.AddMinutes(30);
                    if (next <= cursor)
                    {
                        break;
                    }
                    cursor = next;
                }
            }

            if (freeSlots.Any())
            {
                results.Add(new VetAvailableSlots(
                    vet.Id,
                    vet.FullName,
                    vet.Specialization,
                    vet.Clinic.Name,
                    freeSlots));
            }
        }

        return results;
    }

    public async Task<(bool Success, Appointment? Appointment, string? ErrorMessage)> CreateAsync(
        int petId,
        int veterinarianId,
        int serviceId,
        DateOnly appointmentDate,
        TimeOnly startTime,
        string requesterUserId,
        bool isAdmin)
    {
        var pet = await _context.Pets.FindAsync(petId);
        if (pet is null)
        {
            return (false, null, "Seçilen evcil hayvan bulunamadı.");
        }

        if (!isAdmin && pet.OwnerId != requesterUserId)
        {
            return (false, null, "Yalnızca kendi evcil hayvanınız için randevu alabilirsiniz.");
        }

        var service = await _context.Services.FindAsync(serviceId);
        if (service is null)
        {
            return (false, null, "Seçilen hizmet bulunamadı.");
        }

        var vet = await _context.Veterinarians
            .Include(v => v.VeterinarianServices)
            .Include(v => v.Availabilities)
            .FirstOrDefaultAsync(v => v.Id == veterinarianId);

        if (vet is null)
        {
            return (false, null, "Seçilen veteriner hekim bulunamadı.");
        }

        // 1. Hekim bu hizmeti verebiliyor mu?
        if (!vet.VeterinarianServices.Any(vs => vs.ServiceId == serviceId))
        {
            return (false, null, $"{vet.FullName}, seçilen '{service.Name}' hizmetini vermemektedir.");
        }

        // 2. Tarih ve saat uygunluğu + çakışma kontrolü (hizmet süresi dahil)
        var validationError = await ValidateSlotAsync(
            vet,
            petId,
            appointmentDate,
            startTime,
            service.DurationMinutes,
            excludeAppointmentId: null);

        if (validationError is not null)
        {
            return (false, null, validationError);
        }

        var endTime = startTime.AddMinutes(service.DurationMinutes);

        var appointment = new Appointment
        {
            PetId = petId,
            VeterinarianId = veterinarianId,
            ServiceId = serviceId,
            AppointmentDate = appointmentDate,
            StartTime = startTime,
            EndTime = endTime,
            DurationMinutes = service.DurationMinutes,
            Price = service.Price,
            Status = AppointmentStatus.Pending,
            CreatedAt = DateTime.UtcNow
        };

        _context.Appointments.Add(appointment);
        await _context.SaveChangesAsync();

        var created = await GetByIdAsync(appointment.Id);
        return (true, created, null);
    }

    public async Task<(bool Success, string? ErrorMessage)> UpdateScheduleAsync(
        int appointmentId,
        DateOnly appointmentDate,
        TimeOnly startTime)
    {
        var appointment = await _context.Appointments
            .Include(a => a.Veterinarian)
                .ThenInclude(v => v.Availabilities)
            .FirstOrDefaultAsync(a => a.Id == appointmentId);

        if (appointment is null)
        {
            return (false, "Randevu bulunamadı.");
        }

        if (appointment.Status is AppointmentStatus.Completed or AppointmentStatus.Cancelled)
        {
            return (false, "Tamamlanmış veya iptal edilmiş randevunun saati değiştirilemez.");
        }

        var validationError = await ValidateSlotAsync(
            appointment.Veterinarian,
            appointment.PetId,
            appointmentDate,
            startTime,
            appointment.DurationMinutes,
            excludeAppointmentId: appointment.Id);

        if (validationError is not null)
        {
            return (false, validationError);
        }

        appointment.AppointmentDate = appointmentDate;
        appointment.StartTime = startTime;
        appointment.EndTime = startTime.AddMinutes(appointment.DurationMinutes);
        appointment.Status = AppointmentStatus.Pending;

        await _context.SaveChangesAsync();
        return (true, null);
    }

    public async Task<(bool Success, string? ErrorMessage)> UpdateStatusAsync(int appointmentId, AppointmentStatus newStatus)
    {
        var appointment = await _context.Appointments.FindAsync(appointmentId);
        if (appointment is null)
        {
            return (false, "Randevu bulunamadı.");
        }

        appointment.Status = newStatus;
        await _context.SaveChangesAsync();
        return (true, null);
    }

    public async Task<(bool Success, string? ErrorMessage)> CompleteWithNotesAsync(int appointmentId, string examinationNotes)
    {
        var appointment = await _context.Appointments.FindAsync(appointmentId);
        if (appointment is null)
        {
            return (false, "Randevu bulunamadı.");
        }

        if (string.IsNullOrWhiteSpace(examinationNotes))
        {
            return (false, "Muayene notu boş bırakılamaz.");
        }

        appointment.Status = AppointmentStatus.Completed;
        appointment.ExaminationNotes = examinationNotes.Trim();
        await _context.SaveChangesAsync();
        return (true, null);
    }

    public async Task<(bool Success, string? ErrorMessage)> DeleteAsync(int appointmentId)
    {
        var appointment = await _context.Appointments.FindAsync(appointmentId);
        if (appointment is null)
        {
            return (false, "Randevu bulunamadı.");
        }

        _context.Appointments.Remove(appointment);
        await _context.SaveChangesAsync();
        return (true, null);
    }

    private async Task<string?> ValidateSlotAsync(
        Veterinarian vet,
        int petId,
        DateOnly appointmentDate,
        TimeOnly startTime,
        int durationMinutes,
        int? excludeAppointmentId)
    {
        var now = DateTime.Now;
        var today = DateOnly.FromDateTime(now);
        var currentTime = TimeOnly.FromDateTime(now);

        if (appointmentDate < today || (appointmentDate == today && startTime <= currentTime))
        {
            return "Geçmiş bir tarih veya saate randevu oluşturulamaz.";
        }

        var endTime = startTime.AddMinutes(durationMinutes);
        if (endTime <= startTime)
        {
            return "Randevu bitiş saati gün sonunu aşmaktadır.";
        }

        // Hekimin seçilen gün için müsaitlik dilimlerinden birinin tamamen içinde mi?
        var dayAvailabilities = vet.Availabilities
            .Where(a => a.DayOfWeek == appointmentDate.DayOfWeek)
            .ToList();

        if (!dayAvailabilities.Any())
        {
            return $"{vet.FullName}, seçilen günde çalışma/müsaitlik saatine sahip değil.";
        }

        bool fitsAvailability = dayAvailabilities.Any(a =>
            startTime >= a.StartTime && endTime <= a.EndTime);

        if (!fitsAvailability)
        {
            var hours = string.Join(", ", dayAvailabilities.Select(a => $"{a.StartTime:HH:mm}-{a.EndTime:HH:mm}"));
            return $"Seçilen saat aralığı ({startTime:HH:mm}-{endTime:HH:mm}), hekimin bu günkü müsaitlik saatleri ({hours}) dışındadır.";
        }

        // Hekimin aynı gün ve saat aralığında başka aktif randevusu var mı? (Süre dahil çakışma kontrolü)
        var vetConflict = await _context.Appointments.FirstOrDefaultAsync(a =>
            a.VeterinarianId == vet.Id &&
            a.AppointmentDate == appointmentDate &&
            a.Status != AppointmentStatus.Rejected &&
            a.Status != AppointmentStatus.Cancelled &&
            (!excludeAppointmentId.HasValue || a.Id != excludeAppointmentId.Value) &&
            startTime < a.EndTime &&
            endTime > a.StartTime);

        if (vetConflict is not null)
        {
            return $"Hekimin {vetConflict.StartTime:HH:mm}-{vetConflict.EndTime:HH:mm} arasında başka bir randevusu bulunduğundan bu saat uygun değildir.";
        }

        // Aynı evcil hayvanın aynı saat aralığında başka aktif randevusu var mı?
        var petConflict = await _context.Appointments.FirstOrDefaultAsync(a =>
            a.PetId == petId &&
            a.AppointmentDate == appointmentDate &&
            a.Status != AppointmentStatus.Rejected &&
            a.Status != AppointmentStatus.Cancelled &&
            (!excludeAppointmentId.HasValue || a.Id != excludeAppointmentId.Value) &&
            startTime < a.EndTime &&
            endTime > a.StartTime);

        if (petConflict is not null)
        {
            return $"Bu evcil hayvanın {petConflict.StartTime:HH:mm}-{petConflict.EndTime:HH:mm} arasında zaten bir randevusu bulunmaktadır.";
        }

        return null;
    }

    private IQueryable<Appointment> BaseQuery()
    {
        return _context.Appointments
            .Include(a => a.Pet)
                .ThenInclude(p => p.Owner)
            .Include(a => a.Veterinarian)
                .ThenInclude(v => v.Clinic)
            .Include(a => a.Service);
    }
}
