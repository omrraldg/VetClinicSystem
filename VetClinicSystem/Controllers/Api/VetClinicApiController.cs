using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetClinicSystem.Data;
using VetClinicSystem.Models.Dtos;
using VetClinicSystem.Services.Interfaces;

namespace VetClinicSystem.Controllers.Api;

[ApiController]
[Route("api")]
public class VetClinicApiController : ControllerBase
{
    private readonly IVeterinarianService _vetService;
    private readonly IServiceCatalogService _serviceCatalog;
    private readonly IAppointmentService _appointmentService;
    private readonly IPetService _petService;
    private readonly IVaccinationService _vaccinationService;
    private readonly IReportService _reportService;

    public VetClinicApiController(
        IVeterinarianService vetService,
        IServiceCatalogService serviceCatalog,
        IAppointmentService appointmentService,
        IPetService petService,
        IVaccinationService vaccinationService,
        IReportService reportService)
    {
        _vetService = vetService;
        _serviceCatalog = serviceCatalog;
        _appointmentService = appointmentService;
        _petService = petService;
        _vaccinationService = vaccinationService;
        _reportService = reportService;
    }

    // 1. Tüm veteriner hekimleri listeleme (LINQ ile klinik ve uzmanlık filtreleme)
    // GET /api/veterinarians?clinicId=1&specialization=cerrahi
    [HttpGet("veterinarians")]
    [ProducesResponseType(typeof(List<VeterinarianDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<VeterinarianDto>>> GetVeterinarians(
        [FromQuery] int? clinicId,
        [FromQuery] string? specialization)
    {
        var vets = await _vetService.GetAllAsync(clinicId);

        if (!string.IsNullOrWhiteSpace(specialization))
        {
            var term = specialization.Trim();
            vets = vets
                .Where(v => v.Specialization.Contains(term, StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        var dtos = vets.Select(v => new VeterinarianDto(
            v.Id,
            v.FullName,
            v.Specialization,
            v.Clinic.Name,
            v.VeterinarianServices.Select(vs => vs.Service.Name).OrderBy(n => n).ToList()
        )).ToList();

        return Ok(dtos);
    }

    // Tekil veteriner bilgisi (404 Not Found örneği)
    // GET /api/veterinarians/5
    [HttpGet("veterinarians/{id:int}")]
    [ProducesResponseType(typeof(VeterinarianDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<VeterinarianDto>> GetVeterinarianById(int id)
    {
        var vet = await _vetService.GetByIdAsync(id);
        if (vet is null)
        {
            return NotFound(new { error = $"ID={id} olan veteriner hekim bulunamadı." });
        }

        var dto = new VeterinarianDto(
            vet.Id,
            vet.FullName,
            vet.Specialization,
            vet.Clinic.Name,
            vet.VeterinarianServices.Select(vs => vs.Service.Name).OrderBy(n => n).ToList()
        );

        return Ok(dto);
    }

    // 2. Belirli bir tarihte, seçilen hizmet için uygun hekimleri ve boş saatleri getirme
    // GET /api/veterinarians/available?serviceId=1&date=2026-12-15
    [HttpGet("veterinarians/available")]
    [ProducesResponseType(typeof(List<AvailableVeterinarianDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<List<AvailableVeterinarianDto>>> GetAvailableVeterinarians(
        [FromQuery] int serviceId,
        [FromQuery] DateOnly? date)
    {
        if (serviceId <= 0)
        {
            return BadRequest(new { error = "Geçerli bir serviceId parametresi gereklidir." });
        }

        if (!date.HasValue)
        {
            return BadRequest(new { error = "Tarih (date=YYYY-MM-DD) parametresi zorunludur." });
        }

        var service = await _serviceCatalog.GetByIdAsync(serviceId);
        if (service is null)
        {
            return NotFound(new { error = $"ID={serviceId} olan hizmet bulunamadı." });
        }

        var slots = await _appointmentService.GetAvailableSlotsAsync(serviceId, date.Value);
        var dtos = slots.Select(s => new AvailableVeterinarianDto(
            s.VeterinarianId,
            s.VeterinarianName,
            s.Specialization,
            s.ClinicName,
            s.AvailableStartTimes.Select(t => t.ToString("HH:mm")).ToList()
        )).ToList();

        return Ok(dtos);
    }

    // 3. Bir evcil hayvanın aşı geçmişini ve yaklaşan aşılarını getirme (IDOR korumalı)
    // GET /api/pets/1/vaccinations
    [Authorize]
    [HttpGet("pets/{petId:int}/vaccinations")]
    [ProducesResponseType(typeof(PetVaccinationReportDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PetVaccinationReportDto>> GetPetVaccinations(int petId)
    {
        var pet = await _petService.GetByIdAsync(petId);
        if (pet is null)
        {
            return NotFound(new { error = $"ID={petId} olan evcil hayvan bulunamadı." });
        }

        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        bool canAccess = User.IsInRole(AppRoles.Admin)
            || User.IsInRole(AppRoles.Veteriner)
            || pet.OwnerId == currentUserId;

        if (!canAccess)
        {
            return Forbid();
        }

        var vaccinations = await _vaccinationService.GetByPetIdAsync(petId);
        var today = DateOnly.FromDateTime(DateTime.Today);

        var past = vaccinations
            .Select(v => new VaccinationItemDto(v.Id, v.VaccineName, v.DateAdministered, v.NextDueDate, v.Notes))
            .ToList();

        var upcoming = vaccinations
            .Where(v => v.NextDueDate.HasValue && v.NextDueDate.Value >= today)
            .OrderBy(v => v.NextDueDate)
            .Select(v => new VaccinationItemDto(v.Id, v.VaccineName, v.DateAdministered, v.NextDueDate, v.Notes))
            .ToList();

        var report = new PetVaccinationReportDto(
            pet.Id,
            pet.Name,
            pet.Species,
            pet.Breed,
            past,
            upcoming);

        return Ok(report);
    }

    // 4. Hizmet türüne göre randevu sayısı ve ciro raporu (LINQ GroupBy)
    // GET /api/reports/revenue?clinicId=&fromDate=&toDate=
    [Authorize(Roles = AppRoles.Admin)]
    [HttpGet("reports/revenue")]
    [ProducesResponseType(typeof(List<ServiceRevenueReportDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<List<ServiceRevenueReportDto>>> GetRevenueReport(
        [FromQuery] int? clinicId,
        [FromQuery] DateOnly? fromDate,
        [FromQuery] DateOnly? toDate)
    {
        if (fromDate.HasValue && toDate.HasValue && fromDate.Value > toDate.Value)
        {
            return BadRequest(new { error = "Başlangıç tarihi bitiş tarihinden sonra olamaz." });
        }

        var report = await _reportService.GetServiceRevenueReportAsync(clinicId, fromDate, toDate);
        return Ok(report);
    }

    // 5. REST API üzerinden randevu oluşturma (201 Created / 400 Bad Request örneği)
    // POST /api/appointments
    [Authorize]
    [HttpPost("appointments")]
    [ProducesResponseType(typeof(AppointmentSummaryDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<AppointmentSummaryDto>> CreateAppointment([FromBody] CreateAppointmentRequestDto request)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var isAdmin = User.IsInRole(AppRoles.Admin);

        var result = await _appointmentService.CreateAsync(
            request.PetId,
            request.VeterinarianId,
            request.ServiceId,
            request.AppointmentDate,
            request.StartTime,
            userId,
            isAdmin);

        if (!result.Success || result.Appointment is null)
        {
            return BadRequest(new { error = result.ErrorMessage });
        }

        var a = result.Appointment;
        var dto = new AppointmentSummaryDto(
            a.Id,
            a.Pet.Name,
            a.Veterinarian.FullName,
            a.Veterinarian.Clinic.Name,
            a.Service.Name,
            a.AppointmentDate,
            a.StartTime.ToString("HH:mm"),
            a.EndTime.ToString("HH:mm"),
            a.DurationMinutes,
            a.Price,
            a.Status.ToString());

        return CreatedAtAction(nameof(GetAppointmentById), new { id = a.Id }, dto);
    }

    // GET /api/appointments/1
    [Authorize]
    [HttpGet("appointments/{id:int}")]
    [ProducesResponseType(typeof(AppointmentSummaryDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AppointmentSummaryDto>> GetAppointmentById(int id)
    {
        var a = await _appointmentService.GetByIdAsync(id);
        if (a is null)
        {
            return NotFound(new { error = $"ID={id} olan randevu bulunamadı." });
        }

        var uid = User.FindFirstValue(ClaimTypes.NameIdentifier);
        bool canAccess = User.IsInRole(AppRoles.Admin)
            || a.Pet.OwnerId == uid
            || a.Veterinarian.UserId == uid;

        if (!canAccess)
        {
            return Forbid();
        }

        var dto = new AppointmentSummaryDto(
            a.Id,
            a.Pet.Name,
            a.Veterinarian.FullName,
            a.Veterinarian.Clinic.Name,
            a.Service.Name,
            a.AppointmentDate,
            a.StartTime.ToString("HH:mm"),
            a.EndTime.ToString("HH:mm"),
            a.DurationMinutes,
            a.Price,
            a.Status.ToString());

        return Ok(dto);
    }
}
