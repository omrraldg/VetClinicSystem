using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetClinicSystem.Data;
using VetClinicSystem.Models.Entities;
using VetClinicSystem.Models.ViewModels;
using VetClinicSystem.Services.Interfaces;

namespace VetClinicSystem.Controllers;

[Authorize]
public class VaccinationsController : Controller
{
    private readonly IVaccinationService _vaccinationService;
    private readonly IPetService _petService;

    public VaccinationsController(IVaccinationService vaccinationService, IPetService petService)
    {
        _vaccinationService = vaccinationService;
        _petService = petService;
    }

    [HttpGet]
    public async Task<IActionResult> Create(int petId)
    {
        var pet = await _petService.GetByIdAsync(petId);
        if (pet is null)
        {
            return NotFound();
        }

        if (!CanManagePetVaccinations(pet.OwnerId))
        {
            return Forbid();
        }

        var model = new VaccinationFormViewModel
        {
            PetId = pet.Id,
            PetName = pet.Name
        };

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(VaccinationFormViewModel model)
    {
        var pet = await _petService.GetByIdAsync(model.PetId);
        if (pet is null)
        {
            return NotFound();
        }

        if (!CanManagePetVaccinations(pet.OwnerId))
        {
            return Forbid();
        }

        if (!ModelState.IsValid)
        {
            model.PetName = pet.Name;
            return View(model);
        }

        var vaccination = new Vaccination
        {
            PetId = model.PetId,
            VaccineName = model.VaccineName,
            DateAdministered = model.DateAdministered,
            NextDueDate = model.NextDueDate,
            Notes = model.Notes
        };

        var result = await _vaccinationService.CreateAsync(vaccination);
        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage!);
            model.PetName = pet.Name;
            return View(model);
        }

        TempData["Success"] = "Aşı kaydı eklendi.";
        return RedirectToAction("Details", "Pets", new { id = model.PetId });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var vaccination = await _vaccinationService.GetByIdAsync(id);
        if (vaccination is null)
        {
            return NotFound();
        }

        if (!CanManagePetVaccinations(vaccination.Pet.OwnerId))
        {
            return Forbid();
        }

        var model = new VaccinationFormViewModel
        {
            Id = vaccination.Id,
            PetId = vaccination.PetId,
            PetName = vaccination.Pet.Name,
            VaccineName = vaccination.VaccineName,
            DateAdministered = vaccination.DateAdministered,
            NextDueDate = vaccination.NextDueDate,
            Notes = vaccination.Notes
        };

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, VaccinationFormViewModel model)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        var existing = await _vaccinationService.GetByIdAsync(id);
        if (existing is null)
        {
            return NotFound();
        }

        if (!CanManagePetVaccinations(existing.Pet.OwnerId))
        {
            return Forbid();
        }

        if (!ModelState.IsValid)
        {
            model.PetId = existing.PetId;
            model.PetName = existing.Pet.Name;
            return View(model);
        }

        var vaccination = new Vaccination
        {
            Id = model.Id,
            PetId = existing.PetId,
            VaccineName = model.VaccineName,
            DateAdministered = model.DateAdministered,
            NextDueDate = model.NextDueDate,
            Notes = model.Notes
        };

        var result = await _vaccinationService.UpdateAsync(vaccination);
        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage!);
            model.PetId = existing.PetId;
            model.PetName = existing.Pet.Name;
            return View(model);
        }

        TempData["Success"] = "Aşı kaydı güncellendi.";
        return RedirectToAction("Details", "Pets", new { id = existing.PetId });
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var vaccination = await _vaccinationService.GetByIdAsync(id);
        if (vaccination is null)
        {
            return NotFound();
        }

        if (!CanManagePetVaccinations(vaccination.Pet.OwnerId))
        {
            return Forbid();
        }

        return View(vaccination);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var vaccination = await _vaccinationService.GetByIdAsync(id);
        if (vaccination is null)
        {
            return NotFound();
        }

        if (!CanManagePetVaccinations(vaccination.Pet.OwnerId))
        {
            return Forbid();
        }

        var petId = vaccination.PetId;
        var result = await _vaccinationService.DeleteAsync(id);
        if (!result.Success)
        {
            TempData["Error"] = result.ErrorMessage;
        }
        else
        {
            TempData["Success"] = "Aşı kaydı silindi.";
        }

        return RedirectToAction("Details", "Pets", new { id = petId });
    }

    private bool CanManagePetVaccinations(string ownerId)
    {
        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return User.IsInRole(AppRoles.Admin)
            || User.IsInRole(AppRoles.Veteriner)
            || ownerId == currentUserId;
    }
}
