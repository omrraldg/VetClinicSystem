using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetClinicSystem.Data;
using VetClinicSystem.Models.Entities;
using VetClinicSystem.Models.ViewModels;
using VetClinicSystem.Services.Interfaces;

namespace VetClinicSystem.Controllers;

public class ClinicsController : Controller
{
    private readonly IClinicService _clinicService;

    public ClinicsController(IClinicService clinicService)
    {
        _clinicService = clinicService;
    }

    // Herkes klinikleri ve çalışma saatlerini görebilir
    public async Task<IActionResult> Index()
    {
        var clinics = await _clinicService.GetAllAsync();
        return View(clinics);
    }

    public async Task<IActionResult> Details(int id)
    {
        var clinic = await _clinicService.GetByIdWithDetailsAsync(id);
        if (clinic is null)
        {
            return NotFound();
        }

        return View(clinic);
    }

    [Authorize(Roles = AppRoles.Admin)]
    [HttpGet]
    public IActionResult Create()
    {
        return View(new ClinicFormViewModel());
    }

    [Authorize(Roles = AppRoles.Admin)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ClinicFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var clinic = new Clinic
        {
            Name = model.Name,
            Address = model.Address,
            PhoneNumber = model.PhoneNumber,
            OpeningTime = model.OpeningTime,
            ClosingTime = model.ClosingTime
        };

        var result = await _clinicService.CreateAsync(clinic);
        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage!);
            return View(model);
        }

        TempData["Success"] = "Klinik başarıyla eklendi.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = AppRoles.Admin)]
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var clinic = await _clinicService.GetByIdAsync(id);
        if (clinic is null)
        {
            return NotFound();
        }

        var model = new ClinicFormViewModel
        {
            Id = clinic.Id,
            Name = clinic.Name,
            Address = clinic.Address,
            PhoneNumber = clinic.PhoneNumber,
            OpeningTime = clinic.OpeningTime,
            ClosingTime = clinic.ClosingTime
        };

        return View(model);
    }

    [Authorize(Roles = AppRoles.Admin)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, ClinicFormViewModel model)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var clinic = new Clinic
        {
            Id = model.Id,
            Name = model.Name,
            Address = model.Address,
            PhoneNumber = model.PhoneNumber,
            OpeningTime = model.OpeningTime,
            ClosingTime = model.ClosingTime
        };

        var result = await _clinicService.UpdateAsync(clinic);
        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage!);
            return View(model);
        }

        TempData["Success"] = "Klinik bilgileri güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = AppRoles.Admin)]
    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var clinic = await _clinicService.GetByIdWithDetailsAsync(id);
        if (clinic is null)
        {
            return NotFound();
        }

        return View(clinic);
    }

    [Authorize(Roles = AppRoles.Admin)]
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var result = await _clinicService.DeleteAsync(id);
        if (!result.Success)
        {
            TempData["Error"] = result.ErrorMessage;
            return RedirectToAction(nameof(Index));
        }

        TempData["Success"] = "Klinik silindi.";
        return RedirectToAction(nameof(Index));
    }
}
