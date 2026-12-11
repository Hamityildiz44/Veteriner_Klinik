using System.ComponentModel.DataAnnotations;

namespace Veteriner_Klinik.Models.Varliklar;

public class VeterinerMusaitlik
{
    public int Id { get; set; }

    [Required]
    public int VeterinerId { get; set; }
    public Veteriner? Veteriner { get; set; }

    [Required]
    public DayOfWeek Gun { get; set; }

    [Required]
    public TimeSpan BaslangicSaati { get; set; }

    [Required]
    public TimeSpan BitisSaati { get; set; }

    public bool AktifMi { get; set; } = true;
}