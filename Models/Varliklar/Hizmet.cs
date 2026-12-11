using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Veteriner_Klinik.Models.Varliklar;

public class Hizmet
{
    public int Id { get; set; }

    [Required]
    public int KlinikId { get; set; }
    public Klinik? Klinik { get; set; }

    [Required(ErrorMessage = "Hizmet adı zorunludur.")]
    [StringLength(100)]
    public string Ad { get; set; } = string.Empty;

    [StringLength(300)]
    public string? Aciklama { get; set; }

    [Range(10, 300, ErrorMessage = "Süre 10 ile 300 dakika arasında olmalıdır.")]
    public int SureDakika { get; set; } = 30;

    [Range(0, 100000, ErrorMessage = "Ücret geçerli bir tutar olmalıdır.")]
    [Column(TypeName = "decimal(10,2)")]
    public decimal Ucret { get; set; }

    public ICollection<VeterinerHizmet> VeterinerHizmetler { get; set; } = new List<VeterinerHizmet>();
    public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();
}