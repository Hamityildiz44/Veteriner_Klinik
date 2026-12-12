using Veteriner_Klinik.Models.Dtos;

namespace Veteriner_Klinik.Services;

public interface IKlinikServisi
{
    Task<List<VeterinerDto>> TumVeterinerleriGetirAsync();
    Task<List<UygunSlotDto>> UygunSaatleriGetirAsync(int hizmetId, DateTime tarih);
    Task<List<AsiBilgiDto>> AsiTakvimiGetirAsync(string hayvanAdi, string? sahipKullaniciId = null);
    Task<List<HizmetCiroRaporDto>> HizmetCiroRaporuGetirAsync();
    Task<RandevuOlusturSonucDto> RandevuOlusturAsync(
        string sahipKullaniciId,
        int evcilHayvanId,
        int hizmetId,
        int veterinerId,
        DateTime baslangicZamani);
}