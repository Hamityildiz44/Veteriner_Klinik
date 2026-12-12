# Veteriner Kliniği Randevu ve Hasta Takip Sistemi (Veteriner_Klinik)

- **Öğrenci Numarası:** G231210377
- **Ad Soyad:** Abdulhamit Yildiz
- **Ders Grubu:** 2. ogretim A Grup
- **GitHub Bağlantısı:** https://github.com/Hamityildiz44/Veteriner_Klinik

## 1. Proje Tanıtımı
Bu proje, **ASP.NET Core MVC (.NET 10 LTS)** kullanılarak geliştirilmiş bir **Veteriner Kliniği Randevu ve Hasta Takip Sistemi**dir. Hayvan sahipleri evcil hayvanlarını ve aşı geçmişlerini yönetebilir, veteriner hekimlerin müsaitlik saatlerine ve hizmet sürelerine göre çakışma kontrolüyle randevu alabilir. Veteriner hekimler kendilerine gelen randevuları onaylayıp muayene notu ve yeni aşı kaydı ekleyebilir. Tüm iş kuralları MVC sayfaları, REST API ve MCP sunucusu tarafından ortak bir servis katmanı (`IKlinikServisi`) üzerinden yürütülür.

### Kullanılan Teknolojiler
- ASP.NET Core MVC (.NET 10 LTS), C#
- Entity Framework Core (Code First, Migration) + SQLite
- ASP.NET Core Identity (Rol bazlı yetkilendirme: `Admin`, `Veteriner`, `Uye`)
- REST API (LINQ + DTO + HTTP durum kodları)
- `ModelContextProtocol.AspNetCore` (MCP Sunucusu)
- Bootstrap 5, HTML5, CSS3, JavaScript, jQuery

---

## 2. Veritabanı Modeli (ER Diyagramı)

```mermaid
erDiagram
    KLINIK ||--o{ HIZMET : sunar
    KLINIK ||--o{ VETERINER : calistirir
    VETERINER ||--o{ VETERINER_HIZMET : verir
    HIZMET ||--o{ VETERINER_HIZMET : icerir
    VETERINER ||--o{ VETERINER_MUSAITLIK : sahip
    EVCIL_HAYVAN ||--o{ ASI_KAYDI : sahip
    EVCIL_HAYVAN ||--o{ RANDEVU : alir
    VETERINER ||--o{ RANDEVU : bakar
    HIZMET ||--o{ RANDEVU : kapsar