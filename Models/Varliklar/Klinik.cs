using System.ComponentModel.DataAnnotations;

namespace Veteriner_Klinik.Models.Varliklar;

public class Klinik
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Klinik adı zorunludur.")]
    [StringLength(120)]
    public string Ad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Adres zorunludur.")]
    [StringLength(250)]
    public string Adres { get; set; } = string.Empty;

    [Required(ErrorMessage = "Telefon zorunludur.")]
    [StringLength(25)]
    public string Telefon { get; set; } = string.Empty;

    public TimeSpan AcilisSaati { get; set; } = new(9, 0, 0);
    public TimeSpan KapanisSaati { get; set; } = new(19, 0, 0);
    public bool AktifMi { get; set; } = true;

    public ICollection<Hizmet> Hizmetler { get; set; } = new List<Hizmet>();
    public ICollection<Veteriner> Veterinerler { get; set; } = new List<Veteriner>();
}