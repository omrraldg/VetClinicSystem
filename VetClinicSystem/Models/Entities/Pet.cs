using System.ComponentModel.DataAnnotations;

namespace VetClinicSystem.Models.Entities;

public class Pet
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Evcil hayvan adı zorunludur.")]
    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Tür alanı zorunludur.")]
    [MaxLength(50)]
    public string Species { get; set; } = string.Empty;

    [Required(ErrorMessage = "Irk alanı zorunludur.")]
    [MaxLength(100)]
    public string Breed { get; set; } = string.Empty; 

    [Required(ErrorMessage = "Doğum tarihi zorunludur.")]
    public DateOnly DateOfBirth { get; set; }

    [Range(0.1, 200, ErrorMessage = "Kilo 0.1 ile 200 kg arasında olmalıdır.")]
    public decimal WeightKg { get; set; }

    [MaxLength(300)]
    public string? PhotoUrl { get; set; }

    [Required]
    public string OwnerId { get; set; } = string.Empty;
    public ApplicationUser Owner { get; set; } = null!;

    public ICollection<Vaccination> Vaccinations { get; set; } = new List<Vaccination>();
    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
}
