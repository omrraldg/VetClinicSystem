namespace VetClinicSystem.Models.Dtos;

public record VeterinarianDto(
    int Id,
    string FullName,
    string Specialization,
    string ClinicName,
    List<string> Services);

public record AvailableVeterinarianDto(
    int VeterinarianId,
    string VeterinarianName,
    string Specialization,
    string ClinicName,
    List<string> AvailableTimes);

public record VaccinationItemDto(
    int Id,
    string VaccineName,
    DateOnly DateAdministered,
    DateOnly? NextDueDate,
    string? Notes);

public record PetVaccinationReportDto(
    int PetId,
    string PetName,
    string Species,
    string Breed,
    List<VaccinationItemDto> PastVaccinations,
    List<VaccinationItemDto> UpcomingVaccinations);

public record ServiceRevenueReportDto(
    int ServiceId,
    string ServiceName,
    string ClinicName,
    int AppointmentCount,
    int CompletedCount,
    decimal TotalRevenue);

public record CreateAppointmentRequestDto(
    int PetId,
    int VeterinarianId,
    int ServiceId,
    DateOnly AppointmentDate,
    TimeOnly StartTime);

public record AppointmentSummaryDto(
    int Id,
    string PetName,
    string VeterinarianName,
    string ClinicName,
    string ServiceName,
    DateOnly AppointmentDate,
    string StartTime,
    string EndTime,
    int DurationMinutes,
    decimal Price,
    string Status);
