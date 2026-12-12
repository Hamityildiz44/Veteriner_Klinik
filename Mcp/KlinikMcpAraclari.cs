using System.ComponentModel;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using ModelContextProtocol.Server;
using Veteriner_Klinik.Data;
using Veteriner_Klinik.Services;

namespace Veteriner_Klinik.Mcp;

[McpServerToolType]
public class KlinikMcpAraclari
{
    private readonly IKlinikServisi _klinikServisi;
    private readonly ApplicationDbContext _db;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public KlinikMcpAraclari(
        IKlinikServisi klinikServisi,
        ApplicationDbContext db,
        IHttpContextAccessor httpContextAccessor)
    {
        _klinikServisi = klinikServisi;
        _db = db;
        _httpContextAccessor = httpContextAccessor;
    }

    private string? GirisYapanKullaniciId =>
        _httpContextAccessor.HttpContext?.User?.FindFirstValue(ClaimTypes.NameIdentifier);

    [McpServerTool(Name = "uygun_saatler")]
    [Description("Belirli bir hizmet ve tarih için (yyyy-AA-gg) boş olan veteriner hekim ve saatleri listeler.")]
    public async Task<string> UygunSaatler(
        [Description("Hizmet ID numarası (ör. 1: Genel Muayene, 2: Karma Aşı)")] int hizmetId,
        [Description("Tarih (yyyy-AA-gg formatında, ör. 2026-12-15)")] string tarih)
    {
        if (!DateTime.TryParse(tarih, out var hedefTarih))
            return "Geçersiz tarih formatı. Lütfen yyyy-AA-gg formatında girin (ör. 2026-12-15).";

        var slotlar = await _klinikServisi.UygunSaatleriGetirAsync(hizmetId, hedefTarih);
        if (slotlar.Count == 0)
            return $"{hedefTarih:dd.MM.yyyy} tarihinde seçilen hizmet için uygun saat bulunamadı.";

        return JsonSerializer.Serialize(slotlar.Select(s => new
        {
            s.VeterinerId,
            s.VeterinerAdSoyad,
            s.UzmanlikAlani,
            s.Saat,
            TarihSaat = s.TarihSaat.ToString("yyyy-MM-ddTHH:mm")
        }));
    }

    [McpServerTool(Name = "asi_takvimi")]
    [Description("Giriş yapmış kullanıcının belirttiği evcil hayvanın geçmiş ve yaklaşan aşı takvimini döndürür.")]
    public async Task<string> AsiTakvimi(
        [Description("Evcil hayvanın adı (ör. Pamuk)")] string hayvanAdi)
    {
        var userId = GirisYapanKullaniciId;
        if (string.IsNullOrEmpty(userId))
            return "Yetkisiz erişim: Lütfen kullanıcı bilgilerinizle doğrulama yapın.";

        var asilar = await _klinikServisi.AsiTakvimiGetirAsync(hayvanAdi, userId);
        if (asilar.Count == 0)
            return $"Size ait '{hayvanAdi}' adlı bir evcil hayvan veya aşı kaydı bulunamadı.";

        return JsonSerializer.Serialize(asilar);
    }

    [McpServerTool(Name = "randevu_olustur")]
    [Description("Giriş yapmış kullanıcının evcil hayvanı için Bekliyor durumunda randevu oluşturur; çakışma varsa nedenini açıklar.")]
    public async Task<string> RandevuOlustur(
        [Description("Evcil hayvanın adı (ör. Pamuk)")] string hayvanAdi,
        [Description("Hizmet ID numarası")] int hizmetId,
        [Description("Veteriner hekim ID numarası")] int veterinerId,
        [Description("Başlangıç tarih ve saati (yyyy-AA-ggTHH:mm formatında)")] string tarihSaat)
    {
        var userId = GirisYapanKullaniciId;
        if (string.IsNullOrEmpty(userId))
            return "Yetkisiz erişim: Lütfen kullanıcı bilgilerinizle doğrulama yapın.";

        if (!DateTime.TryParse(tarihSaat, out var baslangic))
            return "Geçersiz tarih/saat formatı. Örnek: 2026-12-15T10:00";

        var hayvan = await _db.EvcilHayvanlar
            .FirstOrDefaultAsync(e => e.SahipKullaniciId == userId
                                   && e.Ad.ToLower() == hayvanAdi.Trim().ToLower());

        if (hayvan == null)
            return $"Size ait '{hayvanAdi}' adlı bir evcil hayvan bulunamadı.";

        var sonuc = await _klinikServisi.RandevuOlusturAsync(userId, hayvan.Id, hizmetId, veterinerId, baslangic);
        return JsonSerializer.Serialize(sonuc);
    }
}