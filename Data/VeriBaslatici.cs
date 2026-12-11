using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Veteriner_Klinik.Models.Varliklar;

namespace Veteriner_Klinik.Data;

public static class VeriBaslatici
{
    public static async Task BaslatAsync(IServiceProvider hizmetler)
    {
        using var kapsam = hizmetler.CreateScope();
        var db = kapsam.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var rolYoneticisi = kapsam.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var kullaniciYoneticisi = kapsam.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();

        await db.Database.MigrateAsync();

        // 1. Roller
        string[] roller = ["Admin", "Veteriner", "Uye"];
        foreach (var rol in roller)
        {
            if (!await rolYoneticisi.RoleExistsAsync(rol))
                await rolYoneticisi.CreateAsync(new IdentityRole(rol));
        }

        // 2. Admin Kullanicisi (Arkadasinin ogrenci numarasini buraya yazabilirsin)
        const string adminEmail = "ogrencinumarasi@sakarya.edu.tr";
        await KullaniciOlusturAsync(kullaniciYoneticisi, adminEmail, "sau", "Admin");

        // 3. Ornek Veteriner ve Uye Kullanicilari
        var vet1User = await KullaniciOlusturAsync(kullaniciYoneticisi, "dr.ayse@patikent.com", "sau", "Veteriner");
        var vet2User = await KullaniciOlusturAsync(kullaniciYoneticisi, "dr.mehmet@patikent.com", "sau", "Veteriner");
        var uyeUser = await KullaniciOlusturAsync(kullaniciYoneticisi, "uye@patikent.com", "sau", "Uye");

        if (await db.Klinikler.AnyAsync())
            return;

        // 4. Klinik
        var klinik = new Klinik
        {
            Ad = "Patikent Veteriner Kliniği",
            Adres = "Serdivan Cad. No:42, Sakarya",
            Telefon = "0264 555 44 11",
            AcilisSaati = new TimeSpan(9, 0, 0),
            KapanisSaati = new TimeSpan(19, 0, 0),
            AktifMi = true
        };
        db.Klinikler.Add(klinik);
        await db.SaveChangesAsync();

        // 5. Hizmetler
        var muayene = new Hizmet { KlinikId = klinik.Id, Ad = "Genel Muayene", Aciklama = "Kapsamlı fiziksel kontrol", SureDakika = 30, Ucret = 600 };
        var asi = new Hizmet { KlinikId = klinik.Id, Ad = "Karma Aşı", Aciklama = "Yıllık koruyucu aşı uygulaması", SureDakika = 20, Ucret = 850 };
        var kisirlastirma = new Hizmet { KlinikId = klinik.Id, Ad = "Kısırlaştırma", Aciklama = "Cerrahi operasyon ve takip", SureDakika = 90, Ucret = 4500 };
        var dis = new Hizmet { KlinikId = klinik.Id, Ad = "Diş Temizliği", Aciklama = "Ultrasonik tartar temizliği", SureDakika = 45, Ucret = 1800 };
        var bakim = new Hizmet { KlinikId = klinik.Id, Ad = "Tıraş ve Bakım", Aciklama = "Tüy kesimi, banyo ve tırnak bakımı", SureDakika = 60, Ucret = 950 };
        db.Hizmetler.AddRange(muayene, asi, kisirlastirma, dis, bakim);
        await db.SaveChangesAsync();

        // 6. Veterinerler
        var vet1 = new Veteriner
        {
            KlinikId = klinik.Id,
            KullaniciId = vet1User.Id,
            AdSoyad = "Dr. Ayşe Demir",
            UzmanlikAlani = "Küçük Hayvan ve Cerrahi",
            Telefon = "0532 111 22 33",
            Biyografi = "10 yıllık küçük hayvan cerrahisi ve iç hastalıkları deneyimi."
        };
        var vet2 = new Veteriner
        {
            KlinikId = klinik.Id,
            KullaniciId = vet2User.Id,
            AdSoyad = "Dr. Mehmet Kaya",
            UzmanlikAlani = "Dermatoloji ve Ağız-Diş Sağlığı",
            Telefon = "0533 444 55 66",
            Biyografi = "Deri hastalıkları, diş sağlığı ve koruyucu hekimlik uzmanı."
        };
        db.Veterinerler.AddRange(vet1, vet2);
        await db.SaveChangesAsync();

        // 7. Veteriner-Hizmet Eslesmeleri
        db.VeterinerHizmetler.AddRange(
            new VeterinerHizmet { VeterinerId = vet1.Id, HizmetId = muayene.Id },
            new VeterinerHizmet { VeterinerId = vet1.Id, HizmetId = asi.Id },
            new VeterinerHizmet { VeterinerId = vet1.Id, HizmetId = kisirlastirma.Id },
            new VeterinerHizmet { VeterinerId = vet2.Id, HizmetId = muayene.Id },
            new VeterinerHizmet { VeterinerId = vet2.Id, HizmetId = asi.Id },
            new VeterinerHizmet { VeterinerId = vet2.Id, HizmetId = dis.Id },
            new VeterinerHizmet { VeterinerId = vet2.Id, HizmetId = bakim.Id }
        );

        // 8. Haftalik Musaitlikler (Pazartesi - Cumartesi 09:00-18:00)
        DayOfWeek[] calismaGunleri =
        [
            DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday,
            DayOfWeek.Thursday, DayOfWeek.Friday, DayOfWeek.Saturday
        ];
        foreach (var gun in calismaGunleri)
        {
            db.VeterinerMusaitlikler.Add(new VeterinerMusaitlik
            {
                VeterinerId = vet1.Id,
                Gun = gun,
                BaslangicSaati = new TimeSpan(9, 0, 0),
                BitisSaati = new TimeSpan(18, 0, 0),
                AktifMi = true
            });
            db.VeterinerMusaitlikler.Add(new VeterinerMusaitlik
            {
                VeterinerId = vet2.Id,
                Gun = gun,
                BaslangicSaati = new TimeSpan(9, 0, 0),
                BitisSaati = new TimeSpan(18, 0, 0),
                AktifMi = true
            });
        }

        // 9. Ornek Evcil Hayvanlar ve Asilar
        var pamuk = new EvcilHayvan
        {
            SahipKullaniciId = uyeUser.Id,
            Ad = "Pamuk",
            Tur = "Kedi",
            Irk = "British Shorthair",
            DogumTarihi = new DateTime(2023, 5, 14),
            KiloKg = 4.2
        };
        var duman = new EvcilHayvan
        {
            SahipKullaniciId = uyeUser.Id,
            Ad = "Duman",
            Tur = "Köpek",
            Irk = "Golden Retriever",
            DogumTarihi = new DateTime(2022, 9, 3),
            KiloKg = 26.5
        };
        db.EvcilHayvanlar.AddRange(pamuk, duman);
        await db.SaveChangesAsync();

        db.AsiKayitlari.AddRange(
            new AsiKaydi
            {
                EvcilHayvanId = pamuk.Id,
                AsiAdi = "Kedi Karma Aşısı",
                YapildigiTarih = DateTime.Today.AddMonths(-11),
                SonrakiDozTarihi = DateTime.Today.AddDays(20),
                Notlar = "Yıllık rapel dozu yaklaşıyor."
            },
            new AsiKaydi
            {
                EvcilHayvanId = pamuk.Id,
                AsiAdi = "Kuduz Aşısı",
                YapildigiTarih = DateTime.Today.AddMonths(-6),
                SonrakiDozTarihi = DateTime.Today.AddMonths(6),
                Notlar = "Sorunsuz uygulandı."
            },
            new AsiKaydi
            {
                EvcilHayvanId = duman.Id,
                AsiAdi = "Köpek Karma Aşısı",
                YapildigiTarih = DateTime.Today.AddMonths(-3),
                SonrakiDozTarihi = DateTime.Today.AddMonths(9)
            }
        );

        // 10. Ornek Randevular
        db.Randevular.AddRange(
            new Randevu
            {
                EvcilHayvanId = pamuk.Id,
                VeterinerId = vet1.Id,
                HizmetId = muayene.Id,
                BaslangicZamani = DateTime.Today.AddDays(-5).AddHours(10),
                SureDakika = muayene.SureDakika,
                Ucret = muayene.Ucret,
                Durum = RandevuDurumu.Tamamlandi,
                MuayeneNotu = "Genel sağlık durumu iyi, kilo takibi önerildi."
            },
            new Randevu
            {
                EvcilHayvanId = duman.Id,
                VeterinerId = vet2.Id,
                HizmetId = dis.Id,
                BaslangicZamani = DateTime.Today.AddDays(2).AddHours(14),
                SureDakika = dis.SureDakika,
                Ucret = dis.Ucret,
                Durum = RandevuDurumu.Bekliyor
            }
        );

        await db.SaveChangesAsync();
    }

    private static async Task<IdentityUser> KullaniciOlusturAsync(
        UserManager<IdentityUser> kullaniciYoneticisi,
        string email,
        string sifre,
        string rol)
    {
        var kullanici = await kullaniciYoneticisi.FindByEmailAsync(email);
        if (kullanici == null)
        {
            kullanici = new IdentityUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true
            };
            var sonuc = await kullaniciYoneticisi.CreateAsync(kullanici, sifre);
            if (!sonuc.Succeeded)
            {
                var hatalar = string.Join(", ", sonuc.Errors.Select(e => e.Description));
                throw new Exception($"Kullanıcı oluşturulamadı ({email}): {hatalar}");
            }
        }

        if (!await kullaniciYoneticisi.IsInRoleAsync(kullanici, rol))
            await kullaniciYoneticisi.AddToRoleAsync(kullanici, rol);

        return kullanici;
    }
}