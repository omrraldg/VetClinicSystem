using System.ComponentModel;
using System.Security.Claims;
using System.Text.Json;
using ModelContextProtocol.Server;
using VetClinicSystem.Data;
using VetClinicSystem.Services.Interfaces;

namespace VetClinicSystem.Mcp;

[McpServerToolType]
public class VetClinicMcpTools
{
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly IPetService _petService;
    private readonly IVaccinationService _vaccinationService;
    private readonly IAppointmentService _appointmentService;
    private readonly IServiceCatalogService _serviceCatalog;

    private static readonly JsonSerializerOptions JsonOpts = new() { WriteIndented = true };

    public VetClinicMcpTools(
        IHttpContextAccessor httpContextAccessor,
        IPetService petService,
        IVaccinationService vaccinationService,
        IAppointmentService appointmentService,
        IServiceCatalogService serviceCatalog)
    {
        _httpContextAccessor = httpContextAccessor;
        _petService = petService;
        _vaccinationService = vaccinationService;
        _appointmentService = appointmentService;
        _serviceCatalog = serviceCatalog;
    }

    // 1. Kullanıcının kendi evcil hayvanlarını listeler
    [McpServerTool(Name = "hayvanlarim")]
    [Description("Giriş yapmış kullanıcının sistemde kayıtlı kendi evcil hayvanlarını listeler.")]
    public async Task<string> GetMyPetsAsync()
    {
        var (userId, _) = GetAuthenticatedUser();
        var pets = await _petService.GetByOwnerIdAsync(userId);

        if (!pets.Any())
        {
            return "Hesabınıza kayıtlı evcil hayvan bulunmamaktadır.";
        }

        var result = pets.Select(p => new
        {
            p.Id,
            p.Name,
            p.Species,
            p.Breed,
            DateOfBirth = p.DateOfBirth.ToString("yyyy-MM-dd"),
            p.WeightKg,
            VaccinationCount = p.Vaccinations.Count
        });

        return JsonSerializer.Serialize(result, JsonOpts);
    }

    // 2. Belirli bir hizmet ve tarih için uygun hekimleri ve boş saatleri listeler
    [McpServerTool(Name = "uygun_saatler")]
    [Description("Seçilen hizmet ve tarih (YYYY-MM-DD) için müsait veteriner hekimleri ve boş randevu saatlerini listeler.")]
    public async Task<string> GetAvailableSlotsAsync(
        [Description("Hizmet ID değeri (ör. 1)")] int hizmetId,
        [Description("Randevu tarihi (YYYY-MM-DD formatında, ör. 2026-12-20)")] string tarih)
    {
        GetAuthenticatedUser();

        if (!DateOnly.TryParse(tarih, out var parsedDate))
        {
            return "Hata: Tarih formatı geçersiz. Lütfen YYYY-MM-DD formatında giriniz (ör. 2026-12-20).";
        }

        var service = await _serviceCatalog.GetByIdAsync(hizmetId);
        if (service is null)
        {
            return $"Hata: ID={hizmetId} olan hizmet bulunamadı.";
        }

        var slots = await _appointmentService.GetAvailableSlotsAsync(hizmetId, parsedDate);
        if (!slots.Any())
        {
            return $"{parsedDate:yyyy-MM-dd} tarihinde '{service.Name}' hizmeti için uygun hekim veya boş saat bulunmamaktadır.";
        }

        var result = new
        {
            Service = new { service.Id, service.Name, service.DurationMinutes, service.Price, Clinic = service.Clinic.Name },
            Date = parsedDate.ToString("yyyy-MM-dd"),
            AvailableVeterinarians = slots.Select(s => new
            {
                s.VeterinarianId,
                s.VeterinarianName,
                s.Specialization,
                s.ClinicName,
                AvailableTimes = s.AvailableStartTimes.Select(t => t.ToString("HH:mm")).ToList()
            })
        };

        return JsonSerializer.Serialize(result, JsonOpts);
    }

    // 3. Kullanıcının kendi evcil hayvanının geçmiş ve yaklaşan aşılarını döner
    [McpServerTool(Name = "asi_takvimi")]
    [Description("Giriş yapmış kullanıcının belirttiği evcil hayvanının geçmiş ve yaklaşan aşı takvimini döner.")]
    public async Task<string> GetVaccinationScheduleAsync(
        [Description("Evcil hayvanın adı (ör. Pamuk)")] string hayvanAdi)
    {
        var (userId, _) = GetAuthenticatedUser();

        if (string.IsNullOrWhiteSpace(hayvanAdi))
        {
            return "Hata: Evcil hayvan adı boş olamaz.";
        }

        var myPets = await _petService.GetByOwnerIdAsync(userId);
        var pet = myPets.FirstOrDefault(p =>
            p.Name.Equals(hayvanAdi.Trim(), StringComparison.OrdinalIgnoreCase));

        if (pet is null)
        {
            return $"Hesabınızda '{hayvanAdi}' adında bir evcil hayvan bulunamadı.";
        }

        var vaccinations = await _vaccinationService.GetByPetNameForOwnerAsync(userId, pet.Name);
        var today = DateOnly.FromDateTime(DateTime.Today);

        var result = new
        {
            Pet = new { pet.Id, pet.Name, pet.Species, pet.Breed },
            PastVaccinations = vaccinations.Select(v => new
            {
                v.VaccineName,
                DateAdministered = v.DateAdministered.ToString("yyyy-MM-dd"),
                NextDueDate = v.NextDueDate?.ToString("yyyy-MM-dd"),
                v.Notes
            }),
            UpcomingVaccinations = vaccinations
                .Where(v => v.NextDueDate.HasValue && v.NextDueDate.Value >= today)
                .OrderBy(v => v.NextDueDate)
                .Select(v => new
                {
                    v.VaccineName,
                    NextDueDate = v.NextDueDate!.Value.ToString("yyyy-MM-dd")
                })
        };

        return JsonSerializer.Serialize(result, JsonOpts);
    }

    // 4. VERİ YAZAN ARAÇ: "Bekliyor" durumunda yeni randevu oluşturur; çakışma varsa nedenini açıklar
    [McpServerTool(Name = "randevu_olustur")]
    [Description("Giriş yapmış kullanıcının evcil hayvanı için 'Bekliyor' durumunda yeni randevu oluşturur. Çakışma veya uygunsuzluk varsa nedenini açıklar.")]
    public async Task<string> CreateAppointmentAsync(
        [Description("Evcil hayvan ID")] int petId,
        [Description("Veteriner hekim ID")] int veterinerId,
        [Description("Hizmet ID")] int hizmetId,
        [Description("Randevu tarihi (YYYY-MM-DD, ör. 2026-12-20)")] string tarih,
        [Description("Başlangıç saati (HH:mm, ör. 10:00)")] string baslangicSaati)
    {
        var (userId, isAdmin) = GetAuthenticatedUser();

        if (!DateOnly.TryParse(tarih, out var parsedDate))
        {
            return "Hata: Tarih formatı geçersiz. Lütfen YYYY-MM-DD formatında giriniz.";
        }

        if (!TimeOnly.TryParse(baslangicSaati, out var parsedTime))
        {
            return "Hata: Saat formatı geçersiz. Lütfen HH:mm formatında giriniz (ör. 10:30).";
        }

        // MVC ve REST API ile birebir aynı iş kurallarını çalıştıran servis katmanını kullanır
        var outcome = await _appointmentService.CreateAsync(
            petId,
            veterinerId,
            hizmetId,
            parsedDate,
            parsedTime,
            userId,
            isAdmin);

        if (!outcome.Success || outcome.Appointment is null)
        {
            return $"Randevu oluşturulamadı: {outcome.ErrorMessage}";
        }

        var a = outcome.Appointment;
        var summary = new
        {
            Mesaj = "Randevu talebiniz 'Bekliyor' durumunda başarıyla oluşturuldu.",
            RandevuId = a.Id,
            EvcilHayvan = a.Pet.Name,
            Klinik = a.Veterinarian.Clinic.Name,
            Veteriner = a.Veterinarian.FullName,
            Hizmet = a.Service.Name,
            Tarih = a.AppointmentDate.ToString("yyyy-MM-dd"),
            Saat = $"{a.StartTime:HH:mm} - {a.EndTime:HH:mm}",
            SureDakika = a.DurationMinutes,
            UcretTL = a.Price,
            Durum = "Bekliyor"
        };

        return JsonSerializer.Serialize(summary, JsonOpts);
    }

    private (string UserId, bool IsAdmin) GetAuthenticatedUser()
    {
        var user = _httpContextAccessor.HttpContext?.User;
        var userId = user?.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrEmpty(userId))
        {
            throw new UnauthorizedAccessException("Bu MCP aracını kullanmak için kimlik doğrulaması gereklidir.");
        }

        bool isAdmin = user?.IsInRole(AppRoles.Admin) == true;
        return (userId, isAdmin);
    }
}
