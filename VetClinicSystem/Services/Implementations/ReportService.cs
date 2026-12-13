using Microsoft.EntityFrameworkCore;
using VetClinicSystem.Data;
using VetClinicSystem.Models.Dtos;
using VetClinicSystem.Models.Enums;
using VetClinicSystem.Services.Interfaces;

namespace VetClinicSystem.Services.Implementations;

public class ReportService : IReportService
{
    private readonly AppDbContext _context;

    public ReportService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<List<ServiceRevenueReportDto>> GetServiceRevenueReportAsync(
        int? clinicId = null,
        DateOnly? fromDate = null,
        DateOnly? toDate = null)
    {
        // İptal edilen ve reddedilen randevuları hariç tut
        var query = _context.Appointments
            .Include(a => a.Service)
                .ThenInclude(s => s.Clinic)
            .Where(a => a.Status != AppointmentStatus.Cancelled && a.Status != AppointmentStatus.Rejected)
            .AsQueryable();

        if (clinicId.HasValue)
        {
            query = query.Where(a => a.Service.ClinicId == clinicId.Value);
        }

        if (fromDate.HasValue)
        {
            query = query.Where(a => a.AppointmentDate >= fromDate.Value);
        }

        if (toDate.HasValue)
        {
            query = query.Where(a => a.AppointmentDate <= toDate.Value);
        }

        // LINQ GroupBy ile hizmet türüne göre randevu sayısı ve ciro raporu
        return await query
            .GroupBy(a => new
            {
                a.ServiceId,
                ServiceName = a.Service.Name,
                ClinicName = a.Service.Clinic.Name
            })
            .Select(g => new ServiceRevenueReportDto(
                g.Key.ServiceId,
                g.Key.ServiceName,
                g.Key.ClinicName,
                g.Count(),
                g.Count(x => x.Status == AppointmentStatus.Completed),
                g.Sum(x => x.Price)))
            .OrderByDescending(r => r.TotalRevenue)
            .ToListAsync();
    }
}
