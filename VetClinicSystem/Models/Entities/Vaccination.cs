using System.ComponentModel.DataAnnotations;

namespace VetClinicSystem.Models.Entities;

public class Vaccination
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Aşı adı zorunludur.")]
    [MaxLength(150)]
    public string VaccineName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Aşının yapıldığı tarih zorunludur.")]
    public DateOnly DateAdministered { get; set; }

    public DateOnly? NextDueDate { get; set; } 

    [MaxLength(500)]
    public string? Notes { get; set; }

    [Required]
    public int PetId { get; set; }
    public Pet Pet { get; set; } = null!;
}
