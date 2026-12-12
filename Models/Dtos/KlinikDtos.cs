namespace Veteriner_Klinik.Models.Dtos;

public class VeterinerDto
{
    public int Id { get; set; }
    public string AdSoyad { get; set; } = string.Empty;
    public string UzmanlikAlani { get; set; } = string.Empty;
    public string KlinikAdi { get; set; } = string.Empty;
    public List<string> VerdikleriHizmetler { get; set; } = new();
}

public class UygunSlotDto
{
    public int VeterinerId { get; set; }
    public string VeterinerAdSoyad { get; set; } = string.Empty;
    public string UzmanlikAlani { get; set; } = string.Empty;
    public string Saat { get; set; } = string.Empty;
    public DateTime TarihSaat { get; set; }
}

public class AsiBilgiDto
{
    public string HayvanAdi { get; set; } = string.Empty;
    public string Tur { get; set; } = string.Empty;
    public string AsiAdi { get; set; } = string.Empty;
    public DateTime YapildigiTarih { get; set; }
    public DateTime? SonrakiDozTarihi { get; set; }
    public string Durum { get; set; } = string.Empty;
}

public class HizmetCiroRaporDto
{
    public int HizmetId { get; set; }
    public string HizmetAdi { get; set; } = string.Empty;
    public int RandevuSayisi { get; set; }
    public decimal ToplamCiro { get; set; }
}

public class RandevuOlusturSonucDto
{
    public bool Basarili { get; set; }
    public string Mesaj { get; set; } = string.Empty;
    public int? RandevuId { get; set; }
}