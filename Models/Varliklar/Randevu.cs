using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Veteriner_Klinik.Models.Varliklar;

public enum RandevuDurumu
{
    Bekliyor = 0,
    Onaylandi = 1,
    Reddedildi = 2,
    Tamamlandi = 3
}

public class Randevu
{
    public int Id { get; set; }

    [Required]
    public int EvcilHayvanId { get; set; }
    public EvcilHayvan? EvcilHayvan { get; set; }

    [Required]
    public int VeterinerId { get; set; }
    public Veteriner? Veteriner { get; set; }

    [Required]
    public int HizmetId { get; set; }
    public Hizmet? Hizmet { get; set; }

    [Required]
    public DateTime BaslangicZamani { get; set; }

    public int SureDakika { get; set; }

    [Column(TypeName = "decimal(10,2)")]
    public decimal Ucret { get; set; }

    public RandevuDurumu Durum { get; set; } = RandevuDurumu.Bekliyor;

    [StringLength(500)]
    public string? MuayeneNotu { get; set; }

    public DateTime OlusturulmaTarihi { get; set; } = DateTime.Now;
}