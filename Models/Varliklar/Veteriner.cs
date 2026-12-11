using System.ComponentModel.DataAnnotations;

namespace Veteriner_Klinik.Models.Varliklar;

public class Veteriner
{
    public int Id { get; set; }

    [Required]
    public int KlinikId { get; set; }
    public Klinik? Klinik { get; set; }

    // Veteriner rolündeki kullanıcının giriş hesabı ile eşleşmesi için
    public string? KullaniciId { get; set; }

    [Required(ErrorMessage = "Ad Soyad zorunludur.")]
    [StringLength(120)]
    public string AdSoyad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Uzmanlık alanı zorunludur.")]
    [StringLength(150)]
    public string UzmanlikAlani { get; set; } = string.Empty;

    [StringLength(25)]
    public string? Telefon { get; set; }

    [StringLength(400)]
    public string? Biyografi { get; set; }

    public ICollection<VeterinerHizmet> VeterinerHizmetler { get; set; } = new List<VeterinerHizmet>();
    public ICollection<VeterinerMusaitlik> Musaitlikler { get; set; } = new List<VeterinerMusaitlik>();
    public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();
}