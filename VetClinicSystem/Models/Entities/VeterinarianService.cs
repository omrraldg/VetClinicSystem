namespace VetClinicSystem.Models.Entities;

// Çoka-Çok (Many-to-Many) ara tablo: Hangi veteriner hangi hizmetleri verebilir?
public class VeterinarianService
{
    public int VeterinarianId { get; set; }
    public Veterinarian Veterinarian { get; set; } = null!;

    public int ServiceId { get; set; }
    public Service Service { get; set; } = null!;
}
