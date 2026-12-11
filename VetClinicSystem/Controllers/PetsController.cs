using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetClinicSystem.Data;
using VetClinicSystem.Models.Entities;
using VetClinicSystem.Models.ViewModels;
using VetClinicSystem.Services.Interfaces;

namespace VetClinicSystem.Controllers;

[Authorize]
public class PetsController : Controller
{
    private readonly IPetService _petService;
    private readonly IWebHostEnvironment _env;

    private static readonly string[] AllowedExtensions = [".jpg", ".jpeg", ".png", ".webp"];
    private const long MaxFileSizeBytes = 5 * 1024 * 1024; // 5 MB

    public PetsController(IPetService petService, IWebHostEnvironment env)
    {
        _petService = petService;
        _env = env;
    }

    public async Task<IActionResult> Index()
    {
        // Admin ve Veteriner tüm hayvanları görebilir; Üye yalnızca kendi hayvanlarını görür
        if (User.IsInRole(AppRoles.Admin) || User.IsInRole(AppRoles.Veteriner))
        {
            var allPets = await _petService.GetAllAsync();
            return View(allPets);
        }

        var userId = GetCurrentUserId();
        var myPets = await _petService.GetByOwnerIdAsync(userId);
        return View(myPets);
    }

    public async Task<IActionResult> Details(int id)
    {
        var pet = await _petService.GetByIdWithDetailsAsync(id);
        if (pet is null)
        {
            return NotFound();
        }

        // IDOR Koruması: Başka bir üyenin hayvanını adres çubuğundan id değiştirerek görmeyi engelle
        if (!CanViewPet(pet.OwnerId))
        {
            return Forbid();
        }

        return View(pet);
    }

    [HttpGet]
    public IActionResult Create()
    {
        return View(new PetFormViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(PetFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        string? photoUrl = null;
        if (model.Photo is not null && model.Photo.Length > 0)
        {
            var uploadResult = await SavePhotoAsync(model.Photo);
            if (!uploadResult.Success)
            {
                ModelState.AddModelError(nameof(model.Photo), uploadResult.ErrorMessage!);
                return View(model);
            }
            photoUrl = uploadResult.RelativePath;
        }

        var pet = new Pet
        {
            Name = model.Name,
            Species = model.Species,
            Breed = model.Breed,
            DateOfBirth = model.DateOfBirth,
            WeightKg = model.WeightKg,
            PhotoUrl = photoUrl,
            OwnerId = GetCurrentUserId()
        };

        var result = await _petService.CreateAsync(pet);
        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage!);
            return View(model);
        }

        TempData["Success"] = $"{pet.Name} başarıyla kaydedildi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var pet = await _petService.GetByIdAsync(id);
        if (pet is null)
        {
            return NotFound();
        }

        if (!CanModifyPet(pet.OwnerId))
        {
            return Forbid();
        }

        var model = new PetFormViewModel
        {
            Id = pet.Id,
            Name = pet.Name,
            Species = pet.Species,
            Breed = pet.Breed,
            DateOfBirth = pet.DateOfBirth,
            WeightKg = pet.WeightKg,
            ExistingPhotoUrl = pet.PhotoUrl
        };

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, PetFormViewModel model)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        var existingPet = await _petService.GetByIdAsync(id);
        if (existingPet is null)
        {
            return NotFound();
        }

        if (!CanModifyPet(existingPet.OwnerId))
        {
            return Forbid();
        }

        if (!ModelState.IsValid)
        {
            model.ExistingPhotoUrl = existingPet.PhotoUrl;
            return View(model);
        }

        string? newPhotoUrl = null;
        if (model.Photo is not null && model.Photo.Length > 0)
        {
            var uploadResult = await SavePhotoAsync(model.Photo);
            if (!uploadResult.Success)
            {
                ModelState.AddModelError(nameof(model.Photo), uploadResult.ErrorMessage!);
                model.ExistingPhotoUrl = existingPet.PhotoUrl;
                return View(model);
            }
            newPhotoUrl = uploadResult.RelativePath;
            DeletePhotoFile(existingPet.PhotoUrl);
        }

        var pet = new Pet
        {
            Id = model.Id,
            Name = model.Name,
            Species = model.Species,
            Breed = model.Breed,
            DateOfBirth = model.DateOfBirth,
            WeightKg = model.WeightKg,
            PhotoUrl = newPhotoUrl
        };

        var result = await _petService.UpdateAsync(pet);
        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage!);
            model.ExistingPhotoUrl = existingPet.PhotoUrl;
            return View(model);
        }

        TempData["Success"] = "Evcil hayvan bilgileri güncellendi.";
        return RedirectToAction(nameof(Details), new { id = model.Id });
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var pet = await _petService.GetByIdAsync(id);
        if (pet is null)
        {
            return NotFound();
        }

        if (!CanModifyPet(pet.OwnerId))
        {
            return Forbid();
        }

        return View(pet);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var pet = await _petService.GetByIdAsync(id);
        if (pet is null)
        {
            return NotFound();
        }

        if (!CanModifyPet(pet.OwnerId))
        {
            return Forbid();
        }

        var oldPhoto = pet.PhotoUrl;
        var result = await _petService.DeleteAsync(id);
        if (!result.Success)
        {
            TempData["Error"] = result.ErrorMessage;
            return RedirectToAction(nameof(Index));
        }

        DeletePhotoFile(oldPhoto);
        TempData["Success"] = "Evcil hayvan kaydı silindi.";
        return RedirectToAction(nameof(Index));
    }

    private string GetCurrentUserId() => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    private bool CanViewPet(string ownerId)
    {
        return User.IsInRole(AppRoles.Admin)
            || User.IsInRole(AppRoles.Veteriner)
            || ownerId == GetCurrentUserId();
    }

    private bool CanModifyPet(string ownerId)
    {
        return User.IsInRole(AppRoles.Admin) || ownerId == GetCurrentUserId();
    }

    private async Task<(bool Success, string? RelativePath, string? ErrorMessage)> SavePhotoAsync(IFormFile file)
    {
        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!AllowedExtensions.Contains(ext))
        {
            return (false, null, "Sadece .jpg, .jpeg, .png veya .webp formatında fotoğraf yükleyebilirsiniz.");
        }

        if (file.Length > MaxFileSizeBytes)
        {
            return (false, null, "Fotoğraf boyutu en fazla 5 MB olabilir.");
        }

        var uploadsDir = Path.Combine(_env.WebRootPath, "uploads", "pets");
        Directory.CreateDirectory(uploadsDir);

        var fileName = $"{Guid.NewGuid()}{ext}";
        var fullPath = Path.Combine(uploadsDir, fileName);

        await using var stream = new FileStream(fullPath, FileMode.Create);
        await file.CopyToAsync(stream);

        return (true, $"/uploads/pets/{fileName}", null);
    }

    private void DeletePhotoFile(string? relativePath)
    {
        if (string.IsNullOrWhiteSpace(relativePath))
        {
            return;
        }

        var fullPath = Path.Combine(_env.WebRootPath, relativePath.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
        if (System.IO.File.Exists(fullPath))
        {
            System.IO.File.Delete(fullPath);
        }
    }
}
