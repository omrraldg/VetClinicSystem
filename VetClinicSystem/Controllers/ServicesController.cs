using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using VetClinicSystem.Data;
using VetClinicSystem.Models.Entities;
using VetClinicSystem.Models.ViewModels;
using VetClinicSystem.Services.Interfaces;

namespace VetClinicSystem.Controllers;

public class ServicesController : Controller
{
    private readonly IServiceCatalogService _serviceCatalog;
    private readonly IClinicService _clinicService;

    public ServicesController(
        IServiceCatalogService serviceCatalog,
        IClinicService clinicService)
    {
        _serviceCatalog = serviceCatalog;
        _clinicService = clinicService;
    }

    public async Task<IActionResult> Index(int? clinicId)
    {
        var clinics = await _clinicService.GetAllAsync();
        ViewBag.Clinics = new SelectList(clinics, "Id", "Name", clinicId);
        ViewBag.SelectedClinicId = clinicId;

        var services = await _serviceCatalog.GetAllAsync(clinicId);
        return View(services);
    }

    [Authorize(Roles = AppRoles.Admin)]
    [HttpGet]
    public async Task<IActionResult> Create()
    {
        await PopulateClinicsDropdownAsync();
        return View(new ServiceFormViewModel());
    }

    [Authorize(Roles = AppRoles.Admin)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ServiceFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            await PopulateClinicsDropdownAsync(model.ClinicId);
            return View(model);
        }

        var service = new Service
        {
            Name = model.Name,
            Description = model.Description,
            DurationMinutes = model.DurationMinutes,
            Price = model.Price,
            ClinicId = model.ClinicId
        };

        var result = await _serviceCatalog.CreateAsync(service);
        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage!);
            await PopulateClinicsDropdownAsync(model.ClinicId);
            return View(model);
        }

        TempData["Success"] = "Hizmet başarıyla eklendi.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = AppRoles.Admin)]
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var service = await _serviceCatalog.GetByIdAsync(id);
        if (service is null)
        {
            return NotFound();
        }

        var model = new ServiceFormViewModel
        {
            Id = service.Id,
            Name = service.Name,
            Description = service.Description,
            DurationMinutes = service.DurationMinutes,
            Price = service.Price,
            ClinicId = service.ClinicId
        };

        await PopulateClinicsDropdownAsync(model.ClinicId);
        return View(model);
    }

    [Authorize(Roles = AppRoles.Admin)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, ServiceFormViewModel model)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        if (!ModelState.IsValid)
        {
            await PopulateClinicsDropdownAsync(model.ClinicId);
            return View(model);
        }

        var service = new Service
        {
            Id = model.Id,
            Name = model.Name,
            Description = model.Description,
            DurationMinutes = model.DurationMinutes,
            Price = model.Price,
            ClinicId = model.ClinicId
        };

        var result = await _serviceCatalog.UpdateAsync(service);
        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage!);
            await PopulateClinicsDropdownAsync(model.ClinicId);
            return View(model);
        }

        TempData["Success"] = "Hizmet bilgileri güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = AppRoles.Admin)]
    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var service = await _serviceCatalog.GetByIdAsync(id);
        if (service is null)
        {
            return NotFound();
        }

        return View(service);
    }

    [Authorize(Roles = AppRoles.Admin)]
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var result = await _serviceCatalog.DeleteAsync(id);
        if (!result.Success)
        {
            TempData["Error"] = result.ErrorMessage;
            return RedirectToAction(nameof(Index));
        }

        TempData["Success"] = "Hizmet silindi.";
        return RedirectToAction(nameof(Index));
    }

    private async Task PopulateClinicsDropdownAsync(int? selectedClinicId = null)
    {
        var clinics = await _clinicService.GetAllAsync();
        ViewBag.Clinics = new SelectList(clinics, "Id", "Name", selectedClinicId);
    }
}
