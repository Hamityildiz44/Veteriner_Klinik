using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Veteriner_Klinik.Data;
using Veteriner_Klinik.Models.Varliklar;

namespace Veteriner_Klinik.Controllers;

[Authorize(Roles = "Admin")]
public class AdminController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<IdentityUser> _userManager;

    public AdminController(ApplicationDbContext db, UserManager<IdentityUser> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index()
    {
        ViewBag.KlinikSayisi = await _db.Klinikler.CountAsync();
        ViewBag.HizmetSayisi = await _db.Hizmetler.CountAsync();
        ViewBag.VeterinerSayisi = await _db.Veterinerler.CountAsync();
        ViewBag.BekleyenRandevu = await _db.Randevular.CountAsync(r => r.Durum == RandevuDurumu.Bekliyor);
        ViewBag.ToplamHayvan = await _db.EvcilHayvanlar.CountAsync();

        var sonRandevular = await _db.Randevular
            .Include(r => r.EvcilHayvan)
            .Include(r => r.Veteriner)
            .Include(r => r.Hizmet)
            .OrderByDescending(r => r.BaslangicZamani)
            .Take(8)
            .ToListAsync();

        return View(sonRandevular);
    }

    // ================= KLINIK CRUD =================
    public async Task<IActionResult> Klinikler()
        => View(await _db.Klinikler.ToListAsync());

    public IActionResult KlinikForm(int? id)
    {
        if (id == null) return View(new Klinik());
        var klinik = _db.Klinikler.Find(id);
        return klinik == null ? NotFound() : View(klinik);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> KlinikForm(Klinik model)
    {
        if (!ModelState.IsValid) return View(model);

        if (model.Id == 0) _db.Klinikler.Add(model);
        else _db.Klinikler.Update(model);

        await _db.SaveChangesAsync();
        TempData["Basari"] = "Klinik bilgileri kaydedildi.";
        return RedirectToAction(nameof(Klinikler));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> KlinikSil(int id)
    {
        var klinik = await _db.Klinikler.FindAsync(id);
        if (klinik != null)
        {
            _db.Klinikler.Remove(klinik);
            await _db.SaveChangesAsync();
            TempData["Basari"] = "Klinik silindi.";
        }
        return RedirectToAction(nameof(Klinikler));
    }

    // ================= HIZMET CRUD =================
    public async Task<IActionResult> Hizmetler()
        => View(await _db.Hizmetler.Include(h => h.Klinik).ToListAsync());

    public async Task<IActionResult> HizmetForm(int? id)
    {
        ViewBag.Klinikler = new SelectList(await _db.Klinikler.ToListAsync(), "Id", "Ad");
        if (id == null) return View(new Hizmet());
        var hizmet = await _db.Hizmetler.FindAsync(id);
        return hizmet == null ? NotFound() : View(hizmet);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> HizmetForm(Hizmet model)
    {
        if (!ModelState.IsValid)
        {
            ViewBag.Klinikler = new SelectList(await _db.Klinikler.ToListAsync(), "Id", "Ad", model.KlinikId);
            return View(model);
        }

        if (model.Id == 0) _db.Hizmetler.Add(model);
        else _db.Hizmetler.Update(model);

        await _db.SaveChangesAsync();
        TempData["Basari"] = "Hizmet kaydedildi.";
        return RedirectToAction(nameof(Hizmetler));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> HizmetSil(int id)
    {
        var hizmet = await _db.Hizmetler.FindAsync(id);
        if (hizmet != null)
        {
            var randevuVarMi = await _db.Randevular.AnyAsync(r => r.HizmetId == id);
            if (randevuVarMi)
            {
                TempData["Hata"] = "Bu hizmete bağlı randevular olduğu için silinemez.";
                return RedirectToAction(nameof(Hizmetler));
            }
            _db.Hizmetler.Remove(hizmet);
            await _db.SaveChangesAsync();
            TempData["Basari"] = "Hizmet silindi.";
        }
        return RedirectToAction(nameof(Hizmetler));
    }

    // ================= VETERINER CRUD =================
    public async Task<IActionResult> Veterinerler()
    {
        var liste = await _db.Veterinerler
            .Include(v => v.Klinik)
            .Include(v => v.VeterinerHizmetler).ThenInclude(vh => vh.Hizmet)
            .ToListAsync();
        return View(liste);
    }

    public async Task<IActionResult> VeterinerForm(int? id)
    {
        ViewBag.Klinikler = new SelectList(await _db.Klinikler.ToListAsync(), "Id", "Ad");
        ViewBag.TumHizmetler = await _db.Hizmetler.ToListAsync();

        if (id == null)
        {
            ViewBag.SeciliHizmetIds = new List<int>();
            return View(new Veteriner());
        }

        var vet = await _db.Veterinerler
            .Include(v => v.VeterinerHizmetler)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (vet == null) return NotFound();
        ViewBag.SeciliHizmetIds = vet.VeterinerHizmetler.Select(x => x.HizmetId).ToList();
        return View(vet);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> VeterinerForm(Veteriner model, int[] secilenHizmetler, string? hesapEmail, string? hesapSifre)
    {
        if (!ModelState.IsValid)
        {
            ViewBag.Klinikler = new SelectList(await _db.Klinikler.ToListAsync(), "Id", "Ad", model.KlinikId);
            ViewBag.TumHizmetler = await _db.Hizmetler.ToListAsync();
            ViewBag.SeciliHizmetIds = secilenHizmetler.ToList();
            return View(model);
        }

        if (model.Id == 0)
        {
            if (!string.IsNullOrWhiteSpace(hesapEmail) && !string.IsNullOrWhiteSpace(hesapSifre))
            {
                var yeniKullanici = new IdentityUser { UserName = hesapEmail, Email = hesapEmail, EmailConfirmed = true };
                var res = await _userManager.CreateAsync(yeniKullanici, hesapSifre);
                if (res.Succeeded)
                {
                    await _userManager.AddToRoleAsync(yeniKullanici, "Veteriner");
                    model.KullaniciId = yeniKullanici.Id;
                }
            }
            _db.Veterinerler.Add(model);
            await _db.SaveChangesAsync();
        }
        else
        {
            _db.Veterinerler.Update(model);
            var eskiler = _db.VeterinerHizmetler.Where(vh => vh.VeterinerId == model.Id);
            _db.VeterinerHizmetler.RemoveRange(eskiler);
            await _db.SaveChangesAsync();
        }

        foreach (var hId in secilenHizmetler)
        {
            _db.VeterinerHizmetler.Add(new VeterinerHizmet { VeterinerId = model.Id, HizmetId = hId });
        }
        await _db.SaveChangesAsync();

        TempData["Basari"] = "Veteriner hekim kaydedildi.";
        return RedirectToAction(nameof(Veterinerler));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> VeterinerSil(int id)
    {
        var vet = await _db.Veterinerler.FindAsync(id);
        if (vet != null)
        {
            if (await _db.Randevular.AnyAsync(r => r.VeterinerId == id))
            {
                TempData["Hata"] = "Randevusu bulunan hekim silinemez.";
                return RedirectToAction(nameof(Veterinerler));
            }
            _db.Veterinerler.Remove(vet);
            await _db.SaveChangesAsync();
            TempData["Basari"] = "Veteriner silindi.";
        }
        return RedirectToAction(nameof(Veterinerler));
    }

    // ================= MUSAITLIK CRUD =================
    public async Task<IActionResult> Musaitlikler(int? veterinerId)
    {
        ViewBag.Veterinerler = new SelectList(await _db.Veterinerler.ToListAsync(), "Id", "AdSoyad", veterinerId);
        var sorgu = _db.VeterinerMusaitlikler.Include(m => m.Veteriner).AsQueryable();
        if (veterinerId.HasValue)
            sorgu = sorgu.Where(m => m.VeterinerId == veterinerId.Value);

        return View(await sorgu.OrderBy(m => m.VeterinerId).ThenBy(m => m.Gun).ToListAsync());
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> MusaitlikEkle(VeterinerMusaitlik model)
    {
        if (model.BitisSaati <= model.BaslangicSaati)
        {
            TempData["Hata"] = "Bitiş saati başlangıç saatinden büyük olmalıdır.";
            return RedirectToAction(nameof(Musaitlikler), new { veterinerId = model.VeterinerId });
        }

        _db.VeterinerMusaitlikler.Add(model);
        await _db.SaveChangesAsync();
        TempData["Basari"] = "Müsaitlik saati eklendi.";
        return RedirectToAction(nameof(Musaitlikler), new { veterinerId = model.VeterinerId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> MusaitlikSil(int id)
    {
        var kayit = await _db.VeterinerMusaitlikler.FindAsync(id);
        if (kayit != null)
        {
            _db.VeterinerMusaitlikler.Remove(kayit);
            await _db.SaveChangesAsync();
            TempData["Basari"] = "Müsaitlik kaydı silindi.";
        }
        return RedirectToAction(nameof(Musaitlikler));
    }

    // ================= RANDEVU YONETIMI =================
    public async Task<IActionResult> Randevular()
    {
        var randevular = await _db.Randevular
            .Include(r => r.EvcilHayvan)
            .Include(r => r.Veteriner)
            .Include(r => r.Hizmet)
            .OrderByDescending(r => r.BaslangicZamani)
            .ToListAsync();
        return View(randevular);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> RandevuDurumGuncelle(int id, RandevuDurumu durum)
    {
        var randevu = await _db.Randevular.FindAsync(id);
        if (randevu != null)
        {
            randevu.Durum = durum;
            await _db.SaveChangesAsync();
            TempData["Basari"] = $"Randevu durumu '{durum}' olarak güncellendi.";
        }
        return RedirectToAction(nameof(Randevular));
    }
}