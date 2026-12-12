using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using VetClinicSystem.Data;
using VetClinicSystem.Models.Entities;
using VetClinicSystem.Models.Enums;
using VetClinicSystem.Models.ViewModels;
using VetClinicSystem.Services.Interfaces;

namespace VetClinicSystem.Controllers;

[Authorize]
public class AppointmentsController : Controller
{
    private readonly IAppointmentService _appointmentService;
    private readonly IPetService _petService;
    private readonly IServiceCatalogService _serviceCatalog;
    private readonly IVeterinarianService _vetService;

    public AppointmentsController(
        IAppointmentService appointmentService,
        IPetService petService,
        IServiceCatalogService serviceCatalog,
        IVeterinarianService vetService)
    {
        _appointmentService = appointmentService;
        _petService = petService;
        _serviceCatalog = serviceCatalog;
        _vetService = vetService;
    }

    public async Task<IActionResult> Index(AppointmentStatus? status)
    {
        ViewBag.SelectedStatus = status;

        List<Appointment> appointments;
        if (User.IsInRole(AppRoles.Admin))
        {
            appointments = await _appointmentService.GetAllAsync(status);
        }
        else if (User.IsInRole(AppRoles.Veteriner))
        {
            appointments = await _appointmentService.GetByVeterinarianUserIdAsync(GetCurrentUserId());
            if (status.HasValue)
            {
                appointments = appointments.Where(a => a.Status == status.Value).ToList();
            }
        }
        else
        {
            appointments = await _appointmentService.GetByOwnerIdAsync(GetCurrentUserId());
            if (status.HasValue)
            {
                appointments = appointments.Where(a => a.Status == status.Value).ToList();
            }
        }

        return View(appointments);
    }

    public async Task<IActionResult> Details(int id)
    {
        var appointment = await _appointmentService.GetByIdAsync(id);
        if (appointment is null)
        {
            return NotFound();
        }

        // IDOR Koruması: Sadece Admin, ilgili veteriner veya hayvanın sahibi görebilir
        if (!CanViewAppointment(appointment))
        {
            return Forbid();
        }

        return View(appointment);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        await PopulateCreateDropdownsAsync();
        return View(new AppointmentCreateViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(AppointmentCreateViewModel model)
    {
        if (!ModelState.IsValid)
        {
            await PopulateCreateDropdownsAsync(model.PetId, model.ServiceId, model.VeterinarianId);
            return View(model);
        }

        var result = await _appointmentService.CreateAsync(
            model.PetId,
            model.VeterinarianId,
            model.ServiceId,
            model.AppointmentDate,
            model.StartTime,
            GetCurrentUserId(),
            User.IsInRole(AppRoles.Admin));

        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage!);
            await PopulateCreateDropdownsAsync(model.PetId, model.ServiceId, model.VeterinarianId);
            return View(model);
        }

        TempData["Success"] = "Randevu talebiniz 'Bekliyor' durumunda oluşturuldu. Onaylandığında buradan takip edebilirsiniz.";
        return RedirectToAction(nameof(Details), new { id = result.Appointment!.Id });
    }

    // Randevu alma formunda seçilen hizmet + tarih için uygun hekim ve boş saatleri dinamik getirir
    [HttpGet]
    public async Task<IActionResult> GetAvailableSlots(int serviceId, DateOnly date)
    {
        var slots = await _appointmentService.GetAvailableSlotsAsync(serviceId, date);
        var payload = slots.Select(s => new
        {
            s.VeterinarianId,
            s.VeterinarianName,
            s.Specialization,
            s.ClinicName,
            times = s.AvailableStartTimes.Select(t => t.ToString("HH:mm")).ToList()
        });

        return Json(payload);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var appointment = await _appointmentService.GetByIdAsync(id);
        if (appointment is null)
        {
            return NotFound();
        }

        if (!CanEditOrDeleteAppointment(appointment))
        {
            return Forbid();
        }

        var model = new AppointmentEditViewModel
        {
            Id = appointment.Id,
            PetName = appointment.Pet.Name,
            ServiceName = appointment.Service.Name,
            VeterinarianName = appointment.Veterinarian.FullName,
            DurationMinutes = appointment.DurationMinutes,
            AppointmentDate = appointment.AppointmentDate,
            StartTime = appointment.StartTime
        };

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, AppointmentEditViewModel model)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        var appointment = await _appointmentService.GetByIdAsync(id);
        if (appointment is null)
        {
            return NotFound();
        }

        if (!CanEditOrDeleteAppointment(appointment))
        {
            return Forbid();
        }

        if (!ModelState.IsValid)
        {
            model.PetName = appointment.Pet.Name;
            model.ServiceName = appointment.Service.Name;
            model.VeterinarianName = appointment.Veterinarian.FullName;
            model.DurationMinutes = appointment.DurationMinutes;
            return View(model);
        }

        var result = await _appointmentService.UpdateScheduleAsync(id, model.AppointmentDate, model.StartTime);
        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage!);
            model.PetName = appointment.Pet.Name;
            model.ServiceName = appointment.Service.Name;
            model.VeterinarianName = appointment.Veterinarian.FullName;
            model.DurationMinutes = appointment.DurationMinutes;
            return View(model);
        }

        TempData["Success"] = "Randevu tarihi/saati güncellendi ve tekrar onay sürecine alındı.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Veteriner}")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Approve(int id)
    {
        var appointment = await _appointmentService.GetByIdAsync(id);
        if (appointment is null)
        {
            return NotFound();
        }

        if (!CanReviewAppointment(appointment))
        {
            return Forbid();
        }

        await _appointmentService.UpdateStatusAsync(id, AppointmentStatus.Approved);
        TempData["Success"] = "Randevu onaylandı.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Veteriner}")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reject(int id)
    {
        var appointment = await _appointmentService.GetByIdAsync(id);
        if (appointment is null)
        {
            return NotFound();
        }

        if (!CanReviewAppointment(appointment))
        {
            return Forbid();
        }

        await _appointmentService.UpdateStatusAsync(id, AppointmentStatus.Rejected);
        TempData["Success"] = "Randevu reddedildi.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Veteriner}")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Complete(int id, string examinationNotes)
    {
        var appointment = await _appointmentService.GetByIdAsync(id);
        if (appointment is null)
        {
            return NotFound();
        }

        if (!CanReviewAppointment(appointment))
        {
            return Forbid();
        }

        var result = await _appointmentService.CompleteWithNotesAsync(id, examinationNotes);
        if (!result.Success)
        {
            TempData["Error"] = result.ErrorMessage;
        }
        else
        {
            TempData["Success"] = "Randevu tamamlandı ve muayene notu kaydedildi.";
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id)
    {
        var appointment = await _appointmentService.GetByIdAsync(id);
        if (appointment is null)
        {
            return NotFound();
        }

        if (!CanEditOrDeleteAppointment(appointment))
        {
            return Forbid();
        }

        if (appointment.Status == AppointmentStatus.Completed)
        {
            TempData["Error"] = "Tamamlanmış bir randevu iptal edilemez.";
            return RedirectToAction(nameof(Details), new { id });
        }

        await _appointmentService.UpdateStatusAsync(id, AppointmentStatus.Cancelled);
        TempData["Success"] = "Randevu iptal edildi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var appointment = await _appointmentService.GetByIdAsync(id);
        if (appointment is null)
        {
            return NotFound();
        }

        if (!CanEditOrDeleteAppointment(appointment))
        {
            return Forbid();
        }

        return View(appointment);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var appointment = await _appointmentService.GetByIdAsync(id);
        if (appointment is null)
        {
            return NotFound();
        }

        if (!CanEditOrDeleteAppointment(appointment))
        {
            return Forbid();
        }

        await _appointmentService.DeleteAsync(id);
        TempData["Success"] = "Randevu kaydı silindi.";
        return RedirectToAction(nameof(Index));
    }

    private string GetCurrentUserId() => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    private bool CanViewAppointment(Appointment appointment)
    {
        if (User.IsInRole(AppRoles.Admin)) return true;
        var uid = GetCurrentUserId();
        return appointment.Pet.OwnerId == uid || appointment.Veterinarian.UserId == uid;
    }

    private bool CanReviewAppointment(Appointment appointment)
    {
        if (User.IsInRole(AppRoles.Admin)) return true;
        return User.IsInRole(AppRoles.Veteriner) && appointment.Veterinarian.UserId == GetCurrentUserId();
    }

    private bool CanEditOrDeleteAppointment(Appointment appointment)
    {
        if (User.IsInRole(AppRoles.Admin)) return true;
        return appointment.Pet.OwnerId == GetCurrentUserId();
    }

    private async Task PopulateCreateDropdownsAsync(int? petId = null, int? serviceId = null, int? vetId = null)
    {
        var pets = User.IsInRole(AppRoles.Admin)
            ? await _petService.GetAllAsync()
            : await _petService.GetByOwnerIdAsync(GetCurrentUserId());

        var services = await _serviceCatalog.GetAllAsync();
        var vets = await _vetService.GetAllAsync();

        ViewBag.Pets = new SelectList(
            pets.Select(p => new { p.Id, Label = $"{p.Name} ({p.Species})" }),
            "Id", "Label", petId);

        ViewBag.Services = new SelectList(
            services.Select(s => new { s.Id, Label = $"{s.Clinic.Name} — {s.Name} ({s.DurationMinutes} dk, {s.Price:N2} TL)" }),
            "Id", "Label", serviceId);

        ViewBag.Veterinarians = new SelectList(
            vets.Select(v => new { v.Id, Label = $"{v.FullName} ({v.Clinic.Name})" }),
            "Id", "Label", vetId);
    }
}
