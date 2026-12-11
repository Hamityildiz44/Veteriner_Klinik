using System.ComponentModel.DataAnnotations;

namespace Veteriner_Klinik.Models.Varliklar;

public class EvcilHayvan
{
    public int Id { get; set; }

    [Required]
    public string SahipKullaniciId { get; set; } = string.Empty;

    [Required(ErrorMessage = "Hayvan adı zorunludur.")]
    [StringLength(80)]
    public string Ad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Tür zorunludur.")]
    [StringLength(50)]
    public string Tur { get; set; } = string.Empty;

    [Required(ErrorMessage = "Irk zorunludur.")]
    [StringLength(80)]
    public string Irk { get; set; } = string.Empty;

    [DataType(DataType.Date)]
    public DateTime DogumTarihi { get; set; }

    [Range(0.1, 200, ErrorMessage = "Kilo 0.1 ile 200 kg arasında olmalıdır.")]
    public double KiloKg { get; set; }

    [StringLength(300)]
    public string? FotografYolu { get; set; }

    public ICollection<AsiKaydi> AsiKayitlari { get; set; } = new List<AsiKaydi>();
    public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();
}