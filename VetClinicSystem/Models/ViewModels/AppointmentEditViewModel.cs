using System.ComponentModel.DataAnnotations;

namespace VetClinicSystem.Models.ViewModels;

public class AppointmentEditViewModel
{
    public int Id { get; set; }
    public string PetName { get; set; } = string.Empty;
    public string ServiceName { get; set; } = string.Empty;
    public string VeterinarianName { get; set; } = string.Empty;
    public int DurationMinutes { get; set; }

    [Required(ErrorMessage = "Tarih zorunludur.")]
    [Display(Name = "Yeni Tarih")]
    public DateOnly AppointmentDate { get; set; }

    [Required(ErrorMessage = "Başlangıç saati zorunludur.")]
    [Display(Name = "Yeni Başlangıç Saati")]
    public TimeOnly StartTime { get; set; }
}
