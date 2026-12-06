using System.ComponentModel.DataAnnotations;

namespace VetClinicSystem.Models.Entities;

public class Veterinarian
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Hekim adı soyadı zorunludur.")]
    [MaxLength(100)]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Uzmanlık alanı zorunludur.")]
    [MaxLength(200)]
    public string Specialization { get; set; } = string.Empty; // Örn: Küçük Hayvan, Cerrahi, Dermatoloji

    [MaxLength(500)]
    public string? Bio { get; set; }

    // Foreign Key: Hangi klinikte çalışıyor?
    public int ClinicId { get; set; }
    public Clinic Clinic { get; set; } = null!;

    // Foreign Key (1-1): Sisteme giriş yapacağı Identity kullanıcı hesabı
    [Required]
    public string UserId { get; set; } = string.Empty;
    public ApplicationUser User { get; set; } = null!;

    // Navigation Properties
    public ICollection<VeterinarianService> VeterinarianServices { get; set; } = new List<VeterinarianService>();
    public ICollection<VeterinarianAvailability> Availabilities { get; set; } = new List<VeterinarianAvailability>();
    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
}
