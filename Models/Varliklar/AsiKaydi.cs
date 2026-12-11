using System.ComponentModel.DataAnnotations;

namespace Veteriner_Klinik.Models.Varliklar;

public class AsiKaydi
{
    public int Id { get; set; }

    [Required]
    public int EvcilHayvanId { get; set; }
    public EvcilHayvan? EvcilHayvan { get; set; }

    [Required(ErrorMessage = "Aşı adı zorunludur.")]
    [StringLength(120)]
    public string AsiAdi { get; set; } = string.Empty;

    [DataType(DataType.Date)]
    public DateTime YapildigiTarih { get; set; }

    [DataType(DataType.Date)]
    public DateTime? SonrakiDozTarihi { get; set; }

    [StringLength(300)]
    public string? Notlar { get; set; }
}