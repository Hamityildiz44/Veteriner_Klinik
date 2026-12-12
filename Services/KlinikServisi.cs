using Microsoft.EntityFrameworkCore;
using Veteriner_Klinik.Data;
using Veteriner_Klinik.Models.Dtos;
using Veteriner_Klinik.Models.Varliklar;

namespace Veteriner_Klinik.Services;

public class KlinikServisi : IKlinikServisi
{
    private readonly ApplicationDbContext _db;

    public KlinikServisi(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<List<VeterinerDto>> TumVeterinerleriGetirAsync()
    {
        return await _db.Veterinerler
            .Include(v => v.Klinik)
            .Include(v => v.VeterinerHizmetler)
                .ThenInclude(vh => vh.Hizmet)
            .Select(v => new VeterinerDto
            {
                Id = v.Id,
                AdSoyad = v.AdSoyad,
                UzmanlikAlani = v.UzmanlikAlani,
                KlinikAdi = v.Klinik != null ? v.Klinik.Ad : string.Empty,
                VerdikleriHizmetler = v.VeterinerHizmetler
                    .Where(vh => vh.Hizmet != null)
                    .Select(vh => vh.Hizmet!.Ad)
                    .ToList()
            })
            .ToListAsync();
    }

    public async Task<List<UygunSlotDto>> UygunSaatleriGetirAsync(int hizmetId, DateTime tarih)
    {
        var hizmet = await _db.Hizmetler.FindAsync(hizmetId);
        if (hizmet == null)
            return new List<UygunSlotDto>();

        var gun = tarih.DayOfWeek;
        var gunBaslangic = tarih.Date;
        var gunBitis = gunBaslangic.AddDays(1);

        var uygunVeterinerler = await _db.Veterinerler
            .Include(v => v.VeterinerHizmetler)
            .Include(v => v.Musaitlikler)
            .Where(v => v.VeterinerHizmetler.Any(vh => vh.HizmetId == hizmetId)
                     && v.Musaitlikler.Any(m => m.AktifMi && m.Gun == gun))
            .ToListAsync();

        var mevcutRandevular = await _db.Randevular
            .Where(r => r.BaslangicZamani >= gunBaslangic
                     && r.BaslangicZamani < gunBitis
                     && r.Durum != RandevuDurumu.Reddedildi)
            .ToListAsync();

        var sonuclar = new List<UygunSlotDto>();

        foreach (var vet in uygunVeterinerler)
        {
            var musaitlikler = vet.Musaitlikler
                .Where(m => m.AktifMi && m.Gun == gun)
                .ToList();

            var vetRandevulari = mevcutRandevular
                .Where(r => r.VeterinerId == vet.Id)
                .ToList();

            foreach (var m in musaitlikler)
            {
                var adaySaat = m.BaslangicSaati;
                while (adaySaat.Add(TimeSpan.FromMinutes(hizmet.SureDakika)) <= m.BitisSaati)
                {
                    var slotBaslangic = gunBaslangic.Add(adaySaat);
                    var slotBitis = slotBaslangic.AddMinutes(hizmet.SureDakika);

                    bool gecmisMi = slotBaslangic <= DateTime.Now;
                    bool cakisiyorMu = vetRandevulari.Any(r =>
                        slotBaslangic < r.BaslangicZamani.AddMinutes(r.SureDakika) &&
                        slotBitis > r.BaslangicZamani);

                    if (!gecmisMi && !cakisiyorMu)
                    {
                        sonuclar.Add(new UygunSlotDto
                        {
                            VeterinerId = vet.Id,
                            VeterinerAdSoyad = vet.AdSoyad,
                            UzmanlikAlani = vet.UzmanlikAlani,
                            Saat = slotBaslangic.ToString("HH:mm"),
                            TarihSaat = slotBaslangic
                        });
                    }

                    adaySaat = adaySaat.Add(TimeSpan.FromMinutes(30));
                }
            }
        }

        return sonuclar
            .OrderBy(s => s.TarihSaat)
            .ThenBy(s => s.VeterinerAdSoyad)
            .ToList();
    }

    public async Task<List<AsiBilgiDto>> AsiTakvimiGetirAsync(string hayvanAdi, string? sahipKullaniciId = null)
    {
        var sorgu = _db.AsiKayitlari
            .Include(a => a.EvcilHayvan)
            .Where(a => a.EvcilHayvan != null
                     && a.EvcilHayvan.Ad.ToLower() == hayvanAdi.Trim().ToLower());

        if (!string.IsNullOrWhiteSpace(sahipKullaniciId))
            sorgu = sorgu.Where(a => a.EvcilHayvan!.SahipKullaniciId == sahipKullaniciId);

        var kayitlar = await sorgu
            .OrderByDescending(a => a.YapildigiTarih)
            .ToListAsync();

        var bugun = DateTime.Today;

        return kayitlar.Select(a =>
        {
            string durum = "Tamamlandı";
            if (a.SonrakiDozTarihi.HasValue)
            {
                if (a.SonrakiDozTarihi.Value.Date < bugun)
                    durum = "Gecikmiş";
                else if (a.SonrakiDozTarihi.Value.Date <= bugun.AddDays(30))
                    durum = "Yaklaşıyor";
                else
                    durum = "Planlandı";
            }

            return new AsiBilgiDto
            {
                HayvanAdi = a.EvcilHayvan!.Ad,
                Tur = a.EvcilHayvan.Tur,
                AsiAdi = a.AsiAdi,
                YapildigiTarih = a.YapildigiTarih,
                SonrakiDozTarihi = a.SonrakiDozTarihi,
                Durum = durum
            };
        }).ToList();
    }

    public async Task<List<HizmetCiroRaporDto>> HizmetCiroRaporuGetirAsync()
    {
        var veriler = await _db.Hizmetler
            .Select(h => new
            {
                h.Id,
                h.Ad,
                Randevular = h.Randevular
                    .Where(r => r.Durum != RandevuDurumu.Reddedildi)
                    .Select(r => r.Ucret)
                    .ToList()
            })
            .ToListAsync();

        return veriler.Select(v => new HizmetCiroRaporDto
        {
            HizmetId = v.Id,
            HizmetAdi = v.Ad,
            RandevuSayisi = v.Randevular.Count,
            ToplamCiro = v.Randevular.Sum()
        })
        .OrderByDescending(x => x.ToplamCiro)
        .ToList();
    }

    public async Task<RandevuOlusturSonucDto> RandevuOlusturAsync(
        string sahipKullaniciId,
        int evcilHayvanId,
        int hizmetId,
        int veterinerId,
        DateTime baslangicZamani)
    {
        if (baslangicZamani <= DateTime.Now)
            return new RandevuOlusturSonucDto { Basarili = false, Mesaj = "Geçmiş bir tarih veya saate randevu alınamaz." };

        var hayvan = await _db.EvcilHayvanlar.FirstOrDefaultAsync(e => e.Id == evcilHayvanId);
        if (hayvan == null)
            return new RandevuOlusturSonucDto { Basarili = false, Mesaj = "Evcil hayvan bulunamadı." };

        if (hayvan.SahipKullaniciId != sahipKullaniciId)
            return new RandevuOlusturSonucDto { Basarili = false, Mesaj = "Yalnızca kendi evcil hayvanınız için randevu oluşturabilirsiniz." };

        var hizmet = await _db.Hizmetler.FindAsync(hizmetId);
        if (hizmet == null)
            return new RandevuOlusturSonucDto { Basarili = false, Mesaj = "Seçilen hizmet bulunamadı." };

        var veteriner = await _db.Veterinerler
            .Include(v => v.VeterinerHizmetler)
            .Include(v => v.Musaitlikler)
            .FirstOrDefaultAsync(v => v.Id == veterinerId);

        if (veteriner == null)
            return new RandevuOlusturSonucDto { Basarili = false, Mesaj = "Seçilen veteriner hekim bulunamadı." };

        if (!veteriner.VeterinerHizmetler.Any(vh => vh.HizmetId == hizmetId))
            return new RandevuOlusturSonucDto { Basarili = false, Mesaj = $"{veteriner.AdSoyad} bu hizmeti vermemektedir." };

        var bitisZamani = baslangicZamani.AddMinutes(hizmet.SureDakika);
        var gun = baslangicZamani.DayOfWeek;
        var basSaat = baslangicZamani.TimeOfDay;
        var bitSaat = bitisZamani.TimeOfDay;

        bool musaitSaatIcinde = veteriner.Musaitlikler.Any(m =>
            m.AktifMi && m.Gun == gun && basSaat >= m.BaslangicSaati && bitSaat <= m.BitisSaati);

        if (!musaitSaatIcinde)
            return new RandevuOlusturSonucDto { Basarili = false, Mesaj = $"{veteriner.AdSoyad} seçilen gün ve saatte müsait değildir." };

        var gunBas = baslangicZamani.Date;
        var gunSon = gunBas.AddDays(1);

        var vetRandevular = await _db.Randevular
            .Where(r => r.VeterinerId == veterinerId
                     && r.BaslangicZamani >= gunBas
                     && r.BaslangicZamani < gunSon
                     && r.Durum != RandevuDurumu.Reddedildi)
            .ToListAsync();

        var cakisan = vetRandevular.FirstOrDefault(r =>
            baslangicZamani < r.BaslangicZamani.AddMinutes(r.SureDakika) &&
            bitisZamani > r.BaslangicZamani);

        if (cakisan != null)
        {
            var cakismaAraligi = $"{cakisan.BaslangicZamani:HH:mm} - {cakisan.BaslangicZamani.AddMinutes(cakisan.SureDakika):HH:mm}";
            return new RandevuOlusturSonucDto
            {
                Basarili = false,
                Mesaj = $"Seçilen saat dilimi {veteriner.AdSoyad} için {cakismaAraligi} aralığındaki başka bir randevu ile çakışmaktadır."
            };
        }

        var yeniRandevu = new Randevu
        {
            EvcilHayvanId = evcilHayvanId,
            VeterinerId = veterinerId,
            HizmetId = hizmetId,
            BaslangicZamani = baslangicZamani,
            SureDakika = hizmet.SureDakika,
            Ucret = hizmet.Ucret,
            Durum = RandevuDurumu.Bekliyor
        };

        _db.Randevular.Add(yeniRandevu);
        await _db.SaveChangesAsync();

        return new RandevuOlusturSonucDto
        {
            Basarili = true,
            Mesaj = "Randevunuz 'Bekliyor' durumunda oluşturuldu.",
            RandevuId = yeniRandevu.Id
        };
    }
}