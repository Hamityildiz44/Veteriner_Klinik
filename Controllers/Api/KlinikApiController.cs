using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Veteriner_Klinik.Models.Dtos;
using Veteriner_Klinik.Services;

namespace Veteriner_Klinik.Controllers.Api;

[ApiController]
[Route("api/klinik")]
public class KlinikApiController : ControllerBase
{
    private readonly IKlinikServisi _klinikServisi;

    public KlinikApiController(IKlinikServisi klinikServisi)
    {
        _klinikServisi = klinikServisi;
    }

    // 1. Tum veteriner hekimleri listeleme (200 OK)
    // GET: /api/klinik/veterinerler?uzmanlik=Cerrahi
    [HttpGet("veterinerler")]
    public async Task<ActionResult<List<VeterinerDto>>> VeterinerleriGetir([FromQuery] string? uzmanlik)
    {
        var liste = await _klinikServisi.TumVeterinerleriGetirAsync();

        if (!string.IsNullOrWhiteSpace(uzmanlik))
        {
            liste = liste
                .Where(v => v.UzmanlikAlani.Contains(uzmanlik.Trim(), StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        return Ok(liste);
    }

    // 2. Belirli bir tarihte, secilen hizmet icin uygun hekim ve saatleri getirme (200 / 400 / 404)
    // GET: /api/klinik/uygun-hekimler?hizmetId=1&tarih=2026-12-15
    [HttpGet("uygun-hekimler")]
    public async Task<ActionResult<List<UygunSlotDto>>> UygunHekimleriGetir([FromQuery] int hizmetId, [FromQuery] DateTime? tarih)
    {
        if (hizmetId <= 0 || !tarih.HasValue)
            return BadRequest(new { mesaj = "Geçerli bir hizmetId ve tarih parametresi zorunludur." });

        var slotlar = await _klinikServisi.UygunSaatleriGetirAsync(hizmetId, tarih.Value);
        if (slotlar.Count == 0)
            return NotFound(new { mesaj = "Seçilen tarih ve hizmet için uygun hekim/saat bulunamadı." });

        return Ok(slotlar);
    }

    // 3. Bir evcil hayvanin asi gecmisini ve yaklasan asilarini getirme (200 / 400 / 404)
    // GET: /api/klinik/asilar?hayvanAdi=Pamuk
    [HttpGet("asilar")]
    public async Task<ActionResult<List<AsiBilgiDto>>> AsilariGetir([FromQuery] string? hayvanAdi)
    {
        if (string.IsNullOrWhiteSpace(hayvanAdi))
            return BadRequest(new { mesaj = "hayvanAdi parametresi zorunludur." });

        var asilar = await _klinikServisi.AsiTakvimiGetirAsync(hayvanAdi);
        if (asilar.Count == 0)
            return NotFound(new { mesaj = $"'{hayvanAdi}' adlı hayvana ait aşı kaydı bulunamadı." });

        return Ok(asilar);
    }

    // 4. Hizmet turune gore randevu sayisi ve ciro raporu (200 OK)
    // GET: /api/klinik/ciro-raporu
    [HttpGet("ciro-raporu")]
    public async Task<ActionResult<List<HizmetCiroRaporDto>>> CiroRaporu()
    {
        var rapor = await _klinikServisi.HizmetCiroRaporuGetirAsync();
        return Ok(rapor);
    }

    // 5. API uzerinden randevu olusturma (201 Created / 400 BadRequest)
    // POST: /api/klinik/randevu
    [Authorize]
    [HttpPost("randevu")]
    public async Task<IActionResult> RandevuOlustur([FromBody] ApiRandevuIstek istek)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
            return Unauthorized();

        var sonuc = await _klinikServisi.RandevuOlusturAsync(
            userId,
            istek.EvcilHayvanId,
            istek.HizmetId,
            istek.VeterinerId,
            istek.BaslangicZamani);

        if (!sonuc.Basarili)
            return BadRequest(new { mesaj = sonuc.Mesaj });

        return CreatedAtAction(nameof(CiroRaporu), new { id = sonuc.RandevuId }, sonuc);
    }
}

public class ApiRandevuIstek
{
    public int EvcilHayvanId { get; set; }
    public int HizmetId { get; set; }
    public int VeterinerId { get; set; }
    public DateTime BaslangicZamani { get; set; }
}