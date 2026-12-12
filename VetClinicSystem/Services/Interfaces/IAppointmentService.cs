using VetClinicSystem.Models.Entities;
using VetClinicSystem.Models.Enums;

namespace VetClinicSystem.Services.Interfaces;

public record VetAvailableSlots(
    int VeterinarianId,
    string VeterinarianName,
    string Specialization,
    string ClinicName,
    List<TimeOnly> AvailableStartTimes);

public interface IAppointmentService
{
    Task<List<Appointment>> GetAllAsync(AppointmentStatus? status = null);
    Task<List<Appointment>> GetByOwnerIdAsync(string ownerId);
    Task<List<Appointment>> GetByVeterinarianUserIdAsync(string vetUserId);
    Task<Appointment?> GetByIdAsync(int id);
    Task<List<VetAvailableSlots>> GetAvailableSlotsAsync(int serviceId, DateOnly date);
    Task<(bool Success, Appointment? Appointment, string? ErrorMessage)> CreateAsync(
        int petId,
        int veterinarianId,
        int serviceId,
        DateOnly appointmentDate,
        TimeOnly startTime,
        string requesterUserId,
        bool isAdmin);
    Task<(bool Success, string? ErrorMessage)> UpdateScheduleAsync(
        int appointmentId,
        DateOnly appointmentDate,
        TimeOnly startTime);
    Task<(bool Success, string? ErrorMessage)> UpdateStatusAsync(int appointmentId, AppointmentStatus newStatus);
    Task<(bool Success, string? ErrorMessage)> CompleteWithNotesAsync(int appointmentId, string examinationNotes);
    Task<(bool Success, string? ErrorMessage)> DeleteAsync(int appointmentId);
}
