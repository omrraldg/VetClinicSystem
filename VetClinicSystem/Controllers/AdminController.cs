using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VetClinicSystem.Data;
using VetClinicSystem.Models.Enums;
using VetClinicSystem.Models.ViewModels;
using VetClinicSystem.Services.Interfaces;

namespace VetClinicSystem.Controllers;

[Authorize(Roles = AppRoles.Admin)]
public class AdminController : Controller
{
    private readonly AppDbContext _context;
    private readonly IClinicService _clinicService;

    public AdminController(AppDbContext context, IClinicService clinicService)
    {
        _context = context;
        _clinicService = clinicService;
    }

    public async Task<IActionResult> Index()
    {
        var model = new AdminDashboardViewModel
        {
            ClinicCount = await _context.Clinics.CountAsync(),
            ServiceCount = await _context.Services.CountAsync(),
            VeterinarianCount = await _context.Veterinarians.CountAsync(),
            PetCount = await _context.Pets.CountAsync(),
            PendingAppointmentCount = await _context.Appointments
                .CountAsync(a => a.Status == AppointmentStatus.Pending)
        };

        return View(model);
    }

    // REST API (/api/reports/revenue ve /api/veterinarians) üzerinden canlı veri çeken Raporlama sayfası
    public async Task<IActionResult> Reports()
    {
        var clinics = await _clinicService.GetAllAsync();
        ViewBag.Clinics = new SelectList(clinics, "Id", "Name");
        return View();
    }
}
