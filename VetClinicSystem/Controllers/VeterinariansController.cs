using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using VetClinicSystem.Data;
using VetClinicSystem.Models.ViewModels;
using VetClinicSystem.Services.Interfaces;

namespace VetClinicSystem.Controllers;

public class VeterinariansController : Controller
{
    private readonly IVeterinarianService _vetService;
    private readonly IClinicService _clinicService;
    private readonly IServiceCatalogService _serviceCatalog;

    public VeterinariansController(
        IVeterinarianService vetService,
        IClinicService clinicService,
        IServiceCatalogService serviceCatalog)
    {
        _vetService = vetService;
        _clinicService = clinicService;
        _serviceCatalog = serviceCatalog;
    }

    public async Task<IActionResult> Index(int? clinicId)
    {
        var clinics = await _clinicService.GetAllAsync();
        ViewBag.Clinics = new SelectList(clinics, "Id", "Name", clinicId);

        var vets = await _vetService.GetAllAsync(clinicId);
        return View(vets);
    }

    public async Task<IActionResult> Details(int id)
    {
        var vet = await _vetService.GetByIdAsync(id);
        if (vet is null)
        {
            return NotFound();
        }

        return View(vet);
    }

    [Authorize(Roles = AppRoles.Admin)]
    [HttpGet]
    public async Task<IActionResult> Create()
    {
        await PopulateFormListsAsync();
        return View(new VeterinarianCreateViewModel());
    }

    [Authorize(Roles = AppRoles.Admin)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(VeterinarianCreateViewModel model)
    {
        if (!ModelState.IsValid)
        {
            await PopulateFormListsAsync(model.ClinicId);
            return View(model);
        }

        var result = await _vetService.CreateAsync(
            model.FullName,
            model.Email,
            model.Password,
            model.Specialization,
            model.Bio,
            model.ClinicId,
            model.SelectedServiceIds);

        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage!);
            await PopulateFormListsAsync(model.ClinicId);
            return View(model);
        }

        TempData["Success"] = "Veteriner hekim ve kullanıcı hesabı oluşturuldu.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = AppRoles.Admin)]
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var vet = await _vetService.GetByIdAsync(id);
        if (vet is null)
        {
            return NotFound();
        }

        var model = new VeterinarianEditViewModel
        {
            Id = vet.Id,
            FullName = vet.FullName,
            Email = vet.User?.Email ?? string.Empty,
            Specialization = vet.Specialization,
            Bio = vet.Bio,
            ClinicId = vet.ClinicId,
            SelectedServiceIds = vet.VeterinarianServices.Select(vs => vs.ServiceId).ToList()
        };

        await PopulateFormListsAsync(model.ClinicId);
        return View(model);
    }

    [Authorize(Roles = AppRoles.Admin)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, VeterinarianEditViewModel model)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        if (!ModelState.IsValid)
        {
            await PopulateFormListsAsync(model.ClinicId);
            return View(model);
        }

        var result = await _vetService.UpdateAsync(
            model.Id,
            model.FullName,
            model.Specialization,
            model.Bio,
            model.ClinicId,
            model.SelectedServiceIds);

        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage!);
            await PopulateFormListsAsync(model.ClinicId);
            return View(model);
        }

        TempData["Success"] = "Veteriner hekim bilgileri güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = AppRoles.Admin)]
    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var vet = await _vetService.GetByIdAsync(id);
        if (vet is null)
        {
            return NotFound();
        }

        return View(vet);
    }

    [Authorize(Roles = AppRoles.Admin)]
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var result = await _vetService.DeleteAsync(id);
        if (!result.Success)
        {
            TempData["Error"] = result.ErrorMessage;
            return RedirectToAction(nameof(Index));
        }

        TempData["Success"] = "Veteriner hekim silindi.";
        return RedirectToAction(nameof(Index));
    }

    // Giriş yapan veterinerin kendi müsaitlik sayfasına tek tıkla gitmesi için
    [Authorize(Roles = AppRoles.Veteriner)]
    [HttpGet]
    public async Task<IActionResult> MySchedule()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var vet = await _vetService.GetByUserIdAsync(userId);
        if (vet is null)
        {
            return NotFound();
        }

        return RedirectToAction(nameof(Availabilities), new { id = vet.Id });
    }

    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Veteriner}")]
    [HttpGet]
    public async Task<IActionResult> Availabilities(int id)
    {
        var vet = await _vetService.GetByIdAsync(id);
        if (vet is null)
        {
            return NotFound();
        }

        // Güvenlik: Veteriner sadece kendi müsaitliklerini yönetebilir (IDOR koruması)
        if (!CanManageVeterinarian(vet.UserId))
        {
            return Forbid();
        }

        var model = new VeterinarianAvailabilityViewModel
        {
            VeterinarianId = vet.Id,
            VeterinarianName = vet.FullName,
            ClinicName = vet.Clinic.Name,
            ClinicOpeningTime = vet.Clinic.OpeningTime,
            ClinicClosingTime = vet.Clinic.ClosingTime,
            ExistingAvailabilities = vet.Availabilities
                .OrderBy(a => a.DayOfWeek == DayOfWeek.Sunday ? 7 : (int)a.DayOfWeek)
                .ThenBy(a => a.StartTime)
                .ToList()
        };

        return View(model);
    }

    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Veteriner}")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddAvailability(VeterinarianAvailabilityViewModel model)
    {
        var vet = await _vetService.GetByIdAsync(model.VeterinarianId);
        if (vet is null)
        {
            return NotFound();
        }

        if (!CanManageVeterinarian(vet.UserId))
        {
            return Forbid();
        }

        var result = await _vetService.AddAvailabilityAsync(
            model.VeterinarianId,
            model.DayOfWeek,
            model.StartTime,
            model.EndTime);

        if (!result.Success)
        {
            TempData["Error"] = result.ErrorMessage;
        }
        else
        {
            TempData["Success"] = "Müsaitlik saat dilimi eklendi.";
        }

        return RedirectToAction(nameof(Availabilities), new { id = model.VeterinarianId });
    }

    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Veteriner}")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteAvailability(int availabilityId, int veterinarianId)
    {
        var vet = await _vetService.GetByIdAsync(veterinarianId);
        if (vet is null)
        {
            return NotFound();
        }

        if (!CanManageVeterinarian(vet.UserId))
        {
            return Forbid();
        }

        var result = await _vetService.DeleteAvailabilityAsync(availabilityId, veterinarianId);
        if (!result.Success)
        {
            TempData["Error"] = result.ErrorMessage;
        }
        else
        {
            TempData["Success"] = "Müsaitlik dilimi silindi.";
        }

        return RedirectToAction(nameof(Availabilities), new { id = veterinarianId });
    }

    private bool CanManageVeterinarian(string vetUserId)
    {
        if (User.IsInRole(AppRoles.Admin))
        {
            return true;
        }

        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return currentUserId == vetUserId;
    }

    private async Task PopulateFormListsAsync(int? selectedClinicId = null)
    {
        var clinics = await _clinicService.GetAllAsync();
        ViewBag.Clinics = new SelectList(clinics, "Id", "Name", selectedClinicId);
        ViewBag.AllServices = await _serviceCatalog.GetAllAsync();
    }
}
