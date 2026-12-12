using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Veteriner_Klinik.Data;
using Veteriner_Klinik.Models.Varliklar;
using Veteriner_Klinik.Services;

namespace Veteriner_Klinik.Controllers;

[Authorize(Roles = "Uye,Admin")]
public class UyeController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly IKlinikServisi _klinikServisi;
    private readonly IWebHostEnvironment _env;

    public UyeController(ApplicationDbContext db, IKlinikServisi klinikServisi, IWebHostEnvironment env)
    {
        _db = db;
        _klinikServisi = klinikServisi;
        _env = env;
    }

    private string KullaniciId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;

    public async Task<IActionResult> Index()
    {
        var hayvanlar = await _db.EvcilHayvanlar
            .Include(e => e.AsiKayitlari)
            .Where(e => e.SahipKullaniciId == KullaniciId)
            .ToListAsync();

        var randevular = await _db.Randevular
            .Include(r => r.EvcilHayvan)
            .Include(r => r.Veteriner)
            .Include(r => r.Hizmet)
            .Where(r => r.EvcilHayvan != null && r.EvcilHayvan.SahipKullaniciId == KullaniciId)
            .OrderByDescending(r => r.BaslangicZamani)
            .ToListAsync();

        ViewBag.Randevular = randevular;
        return View(hayvanlar);
    }

    // ================= EVCIL HAYVAN CRUD (IDOR KORUMALI) =================
    public async Task<IActionResult> HayvanForm(int? id)
    {
        if (id == null) return View(new EvcilHayvan { DogumTarihi = DateTime.Today.AddYears(-1) });

        var hayvan = await _db.EvcilHayvanlar.FindAsync(id);
        if (hayvan == null) return NotFound();
        if (hayvan.SahipKullaniciId != KullaniciId && !User.IsInRole("Admin")) return Forbid();

        return View(hayvan);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> HayvanForm(EvcilHayvan model, IFormFile? fotograf)
    {
        ModelState.Remove(nameof(EvcilHayvan.SahipKullaniciId));
        if (!ModelState.IsValid) return View(model);

        if (fotograf != null && fotograf.Length > 0)
        {
            var izinliUzantilar = new[] { ".jpg", ".jpeg", ".png", ".webp" };
            var uzanti = Path.GetExtension(fotograf.FileName).ToLowerInvariant();
            if (!izinliUzantilar.Contains(uzanti))
            {
                ModelState.AddModelError("", "Yalnızca jpg, jpeg, png veya webp yükleyebilirsiniz.");
                return View(model);
            }

            var klasor = Path.Combine(_env.WebRootPath, "uploads", "hayvanlar");
            Directory.CreateDirectory(klasor);
            var dosyaAdi = $"{Guid.NewGuid()}{uzanti}";
            var tamYol = Path.Combine(klasor, dosyaAdi);
            using var stream = new FileStream(tamYol, FileMode.Create);
            await fotograf.CopyToAsync(stream);
            model.FotografYolu = $"/uploads/hayvanlar/{dosyaAdi}";
        }

        if (model.Id == 0)
        {
            model.SahipKullaniciId = KullaniciId;
            _db.EvcilHayvanlar.Add(model);
        }
        else
        {
            var mevcut = await _db.EvcilHayvanlar.AsNoTracking().FirstOrDefaultAsync(e => e.Id == model.Id);
            if (mevcut == null) return NotFound();
            if (mevcut.SahipKullaniciId != KullaniciId && !User.IsInRole("Admin")) return Forbid();

            model.SahipKullaniciId = mevcut.SahipKullaniciId;
            if (string.IsNullOrEmpty(model.FotografYolu))
                model.FotografYolu = mevcut.FotografYolu;

            _db.EvcilHayvanlar.Update(model);
        }

        await _db.SaveChangesAsync();
        TempData["Basari"] = "Evcil hayvan bilgileri kaydedildi.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> HayvanDetay(int id)
    {
        var hayvan = await _db.EvcilHayvanlar
            .Include(e => e.AsiKayitlari)
            .Include(e => e.Randevular).ThenInclude(r => r.Hizmet)
            .Include(e => e.Randevular).ThenInclude(r => r.Veteriner)
            .FirstOrDefaultAsync(e => e.Id == id);

        if (hayvan == null) return NotFound();
        if (hayvan.SahipKullaniciId != KullaniciId && !User.IsInRole("Admin")) return Forbid();

        return View(hayvan);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> HayvanSil(int id)
    {
        var hayvan = await _db.EvcilHayvanlar.FindAsync(id);
        if (hayvan == null) return NotFound();
        if (hayvan.SahipKullaniciId != KullaniciId && !User.IsInRole("Admin")) return Forbid();

        if (await _db.Randevular.AnyAsync(r => r.EvcilHayvanId == id))
        {
            TempData["Hata"] = "Randevu kaydı bulunan evcil hayvan silinemez.";
            return RedirectToAction(nameof(Index));
        }

        _db.EvcilHayvanlar.Remove(hayvan);
        await _db.SaveChangesAsync();
        TempData["Basari"] = "Evcil hayvan kaydı silindi.";
        return RedirectToAction(nameof(Index));
    }

    // ================= DINAMIK RANDEVU ALMA =================
    public async Task<IActionResult> RandevuAl()
    {
        var hayvanlar = await _db.EvcilHayvanlar
            .Where(e => e.SahipKullaniciId == KullaniciId)
            .ToListAsync();

        if (!hayvanlar.Any())
        {
            TempData["Hata"] = "Randevu alabilmek için önce en az bir evcil hayvan eklemelisiniz.";
            return RedirectToAction(nameof(HayvanForm));
        }

        ViewBag.Hayvanlar = new SelectList(hayvanlar, "Id", "Ad");
        ViewBag.Hizmetler = await _db.Hizmetler.ToListAsync();
        return View();
    }

    [HttpGet]
    public async Task<IActionResult> UygunSaatler(int hizmetId, DateTime tarih)
    {
        var slotlar = await _klinikServisi.UygunSaatleriGetirAsync(hizmetId, tarih);
        return Json(slotlar.Select(s => new
        {
            s.VeterinerId,
            s.VeterinerAdSoyad,
            s.UzmanlikAlani,
            s.Saat,
            TarihSaatIso = s.TarihSaat.ToString("yyyy-MM-ddTHH:mm:ss")
        }));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> RandevuAl(int evcilHayvanId, int hizmetId, int veterinerId, DateTime tarihSaat)
    {
        var sonuc = await _klinikServisi.RandevuOlusturAsync(KullaniciId, evcilHayvanId, hizmetId, veterinerId, tarihSaat);
        if (!sonuc.Basarili)
        {
            TempData["Hata"] = sonuc.Mesaj;
            return RedirectToAction(nameof(RandevuAl));
        }

        TempData["Basari"] = sonuc.Mesaj;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> RandevuIptal(int id)
    {
        var randevu = await _db.Randevular
            .Include(r => r.EvcilHayvan)
            .FirstOrDefaultAsync(r => r.Id == id);

        if (randevu == null) return NotFound();
        if (randevu.EvcilHayvan?.SahipKullaniciId != KullaniciId && !User.IsInRole("Admin")) return Forbid();

        if (randevu.Durum == RandevuDurumu.Bekliyor)
        {
            _db.Randevular.Remove(randevu);
            await _db.SaveChangesAsync();
            TempData["Basari"] = "Randevu talebiniz iptal edildi.";
        }
        return RedirectToAction(nameof(Index));
    }
}