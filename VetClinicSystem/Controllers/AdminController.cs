using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetClinicSystem.Data;
using VetClinicSystem.Models.Enums;
using VetClinicSystem.Models.ViewModels;

namespace VetClinicSystem.Controllers;

[Authorize(Roles = AppRoles.Admin)]
public class AdminController : Controller
{
    private readonly AppDbContext _context;

    public AdminController(AppDbContext context)
    {
        _context = context;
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
}
