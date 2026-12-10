using System.ComponentModel.DataAnnotations;

namespace VetClinicSystem.Models.ViewModels;

public class VeterinarianEditViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Ad Soyad zorunludur.")]
    [MaxLength(100)]
    [Display(Name = "Hekim Adı Soyadı")]
    public string FullName { get; set; } = string.Empty;

    [Display(Name = "Giriş E-postası")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Uzmanlık alanı zorunludur.")]
    [MaxLength(200)]
    [Display(Name = "Uzmanlık Alanları")]
    public string Specialization { get; set; } = string.Empty;

    [MaxLength(500)]
    [Display(Name = "Kısa Özgeçmiş / Not")]
    public string? Bio { get; set; }

    [Required(ErrorMessage = "Klinik seçimi zorunludur.")]
    [Display(Name = "Çalıştığı Klinik")]
    public int ClinicId { get; set; }

    [Display(Name = "Verebildiği Hizmetler")]
    public List<int> SelectedServiceIds { get; set; } = new();
}
