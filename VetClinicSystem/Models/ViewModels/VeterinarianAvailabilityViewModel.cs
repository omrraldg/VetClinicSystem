using System.ComponentModel.DataAnnotations;
using VetClinicSystem.Models.Entities;

namespace VetClinicSystem.Models.ViewModels;

public class VeterinarianAvailabilityViewModel
{
    public int VeterinarianId { get; set; }
    public string VeterinarianName { get; set; } = string.Empty;
    public string ClinicName { get; set; } = string.Empty;
    public TimeOnly ClinicOpeningTime { get; set; }
    public TimeOnly ClinicClosingTime { get; set; }

    public List<VeterinarianAvailability> ExistingAvailabilities { get; set; } = new();

    // Yeni müsaitlik ekleme formu alanları
    [Required(ErrorMessage = "Gün seçimi zorunludur.")]
    [Display(Name = "Gün")]
    public DayOfWeek DayOfWeek { get; set; } = DayOfWeek.Monday;

    [Required(ErrorMessage = "Başlangıç saati zorunludur.")]
    [Display(Name = "Başlangıç Saati")]
    public TimeOnly StartTime { get; set; } = new TimeOnly(9, 0);

    [Required(ErrorMessage = "Bitiş saati zorunludur.")]
    [Display(Name = "Bitiş Saati")]
    public TimeOnly EndTime { get; set; } = new TimeOnly(17, 0);
}
