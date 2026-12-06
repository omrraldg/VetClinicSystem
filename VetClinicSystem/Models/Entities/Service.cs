using System.ComponentModel.DataAnnotations;

namespace VetClinicSystem.Models.Entities;

public class Service
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Hizmet adı zorunludur.")]
    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? Description { get; set; }

    [Range(5, 480, ErrorMessage = "Süre 5 ile 480 dakika arasında olmalıdır.")]
    public int DurationMinutes { get; set; }

    [Range(0, 100000, ErrorMessage = "Ücret 0 veya daha büyük olmalıdır.")]
    public decimal Price { get; set; }

    // Foreign Key (Bu hizmet hangi kliniğe ait?)
    public int ClinicId { get; set; }
    public Clinic Clinic { get; set; } = null!;

    // Navigation Properties
    public ICollection<VeterinarianService> VeterinarianServices { get; set; } = new List<VeterinarianService>();
    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
}
