using System.ComponentModel.DataAnnotations;
using VetClinicSystem.Models.Enums;

namespace VetClinicSystem.Models.Entities;

public class Appointment
{
    public int Id { get; set; }

    // Foreign Keys
    public int PetId { get; set; }
    public Pet Pet { get; set; } = null!;

    public int VeterinarianId { get; set; }
    public Veterinarian Veterinarian { get; set; } = null!;

    public int ServiceId { get; set; }
    public Service Service { get; set; } = null!;

    // Tarih ve saat bilgileri
    [Required]
    public DateOnly AppointmentDate { get; set; }

    [Required]
    public TimeOnly StartTime { get; set; }

    [Required]
    public TimeOnly EndTime { get; set; }

    // Randevu anındaki hizmet süresi ve ücretinin anlık kopyası (snapshot)
    public int DurationMinutes { get; set; }
    public decimal Price { get; set; }

    // Onay mekanizması: Varsayılan olarak "Bekliyor" (Pending) başlar
    public AppointmentStatus Status { get; set; } = AppointmentStatus.Pending;

    // Tamamlanan randevu için veteriner hekimin gireceği muayene notu
    [MaxLength(2000)]
    public string? ExaminationNotes { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
