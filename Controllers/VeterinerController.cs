using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Veteriner_Klinik.Data;
using Veteriner_Klinik.Models.Varliklar;

namespace Veteriner_Klinik.Controllers;

[Authorize(Roles = "Veteriner")]
public class VeterinerController : Controller
{
    private readonly ApplicationDbContext _db;

    public VeterinerController(ApplicationDbContext db)
    {
        _db = db;
    }

    private async Task<Veteriner?> GirisYapanVeterineriGetirAsync()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId)) return null;
        return await _db.Veterinerler.FirstOrDefaultAsync(v => v.KullaniciId == userId);
    }

    public async Task<IActionResult> Index()
    {
        var veteriner = await GirisYapanVeterineriGetirAsync();
        if (veteriner == null)
            return Content("Bu kullanıcı hesabına bağlı bir veteriner profili bulunamadı.");

        ViewBag.VeterinerAd = veteriner.AdSoyad;

        var randevular = await _db.Randevular
            .Include(r => r.EvcilHayvan)
            .Include(r => r.Hizmet)
            .Where(r => r.VeterinerId == veteriner.Id)
            .OrderByDescending(r => r.BaslangicZamani)
            .ToListAsync();

        return View(randevular);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DurumDegistir(int id, RandevuDurumu durum)
    {
        var veteriner = await GirisYapanVeterineriGetirAsync();
        if (veteriner == null) return Forbid();

        var randevu = await _db.Randevular.FirstOrDefaultAsync(r => r.Id == id);
        if (randevu == null) return NotFound();

        if (randevu.VeterinerId != veteriner.Id)
            return Forbid();

        if (durum is RandevuDurumu.Onaylandi or RandevuDurumu.Reddedildi)
        {
            randevu.Durum = durum;
            await _db.SaveChangesAsync();
            TempData["Basari"] = $"Randevu '{durum}' olarak güncellendi.";
        }

        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Muayene(int id)
    {
        var veteriner = await GirisYapanVeterineriGetirAsync();
        if (veteriner == null) return Forbid();

        var randevu = await _db.Randevular
            .Include(r => r.EvcilHayvan)!.ThenInclude(e => e!.AsiKayitlari)
            .Include(r => r.Hizmet)
            .FirstOrDefaultAsync(r => r.Id == id);

        if (randevu == null) return NotFound();
        if (randevu.VeterinerId != veteriner.Id) return Forbid();

        return View(randevu);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> MuayeneTamamla(int id, string muayeneNotu)
    {
        var veteriner = await GirisYapanVeterineriGetirAsync();
        if (veteriner == null) return Forbid();

        var randevu = await _db.Randevular.FirstOrDefaultAsync(r => r.Id == id);
        if (randevu == null) return NotFound();
        if (randevu.VeterinerId != veteriner.Id) return Forbid();

        if (string.IsNullOrWhiteSpace(muayeneNotu))
        {
            TempData["Hata"] = "Muayene notu boş bırakılamaz.";
            return RedirectToAction(nameof(Muayene), new { id });
        }

        randevu.MuayeneNotu = muayeneNotu.Trim();
        randevu.Durum = RandevuDurumu.Tamamlandi;
        await _db.SaveChangesAsync();

        TempData["Basari"] = "Muayene notu kaydedildi ve randevu tamamlandı.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AsiEkle(int randevuId, int evcilHayvanId, string asiAdi, DateTime yapildigiTarih, DateTime? sonrakiDozTarihi, string? notlar)
    {
        var veteriner = await GirisYapanVeterineriGetirAsync();
        if (veteriner == null) return Forbid();

        var randevu = await _db.Randevular.FirstOrDefaultAsync(r => r.Id == randevuId && r.EvcilHayvanId == evcilHayvanId);
        if (randevu == null || randevu.VeterinerId != veteriner.Id) return Forbid();

        if (string.IsNullOrWhiteSpace(asiAdi))
        {
            TempData["Hata"] = "Aşı adı zorunludur.";
            return RedirectToAction(nameof(Muayene), new { id = randevuId });
        }

        _db.AsiKayitlari.Add(new AsiKaydi
        {
            EvcilHayvanId = evcilHayvanId,
            AsiAdi = asiAdi.Trim(),
            YapildigiTarih = yapildigiTarih,
            SonrakiDozTarihi = sonrakiDozTarihi,
            Notlar = notlar?.Trim()
        });
        await _db.SaveChangesAsync();

        TempData["Basari"] = "Aşı kaydı eklendi.";
        return RedirectToAction(nameof(Muayene), new { id = randevuId });
    }
}