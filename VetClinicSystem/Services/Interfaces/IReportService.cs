using VetClinicSystem.Models.Dtos;

namespace VetClinicSystem.Services.Interfaces;

public interface IReportService
{
    Task<List<ServiceRevenueReportDto>> GetServiceRevenueReportAsync(
        int? clinicId = null,
        DateOnly? fromDate = null,
        DateOnly? toDate = null);
}
