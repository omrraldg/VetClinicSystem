using System.ComponentModel.DataAnnotations;

namespace VetClinicSystem.Models.Entities;

public class Clinic
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Klinik adı zorunludur.")]
    [MaxLength(150)]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Adres alanı zorunludur.")]
    [MaxLength(300)]
    public string Address { get; set; } = string.Empty;

    [Required(ErrorMessage = "Telefon numarası zorunludur.")]
    [MaxLength(20)]
    public string PhoneNumber { get; set; } = string.Empty;

    [Required]
    public TimeOnly OpeningTime { get; set; } = new TimeOnly(9, 0);

    [Required]
    public TimeOnly ClosingTime { get; set; } = new TimeOnly(18, 0);

    // Navigation Properties (1-N İlişkiler)
    public ICollection<Service> Services { get; set; } = new List<Service>();
    public ICollection<Veterinarian> Veterinarians { get; set; } = new List<Veterinarian>();
}
