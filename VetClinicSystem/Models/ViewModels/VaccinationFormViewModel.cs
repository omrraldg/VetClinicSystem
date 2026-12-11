using System.ComponentModel.DataAnnotations;

namespace VetClinicSystem.Models.ViewModels;

public class VaccinationFormViewModel
{
    public int Id { get; set; }
    public int PetId { get; set; }
    public string PetName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Aşı adı zorunludur.")]
    [MaxLength(150)]
    [Display(Name = "Aşı Adı")]
    public string VaccineName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Yapıldığı tarih zorunludur.")]
    [Display(Name = "Yapıldığı Tarih")]
    public DateOnly DateAdministered { get; set; } = DateOnly.FromDateTime(DateTime.Today);

    [Display(Name = "Bir Sonraki Doz Tarihi (İsteğe Bağlı)")]
    public DateOnly? NextDueDate { get; set; }

    [MaxLength(500)]
    [Display(Name = "Notlar")]
    public string? Notes { get; set; }
}
