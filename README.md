# VetKlinik – Veteriner Kliniği Randevu ve Hasta Takip Sistemi

- **Öğrenci Numarası:** _ÖĞRENCİ_NUMARASI_
- **Ad Soyad:** _AD SOYAD_
- **Ders Grubu:** _DERS GRUBU_
- **GitHub:** _https://github.com/KULLANICI_ADI/VetKlinik_

---

## Proje Hakkında

VetKlinik, Sakarya Üniversitesi Web Programlama dersi (2026-2027 Güz) kapsamında ASP.NET Core MVC ile geliştirilen bir veteriner kliniği randevu ve hasta takip sistemidir.

Sistemde:

- Klinik çalışma saatleri ve sunulan hizmetler (muayene, aşı, kısırlaştırma, diş temizliği, tıraş ve bakım vb.) süre ve ücretleriyle tanımlanır.
- Veteriner hekimler uzmanlık alanları, verebildikleri hizmetler ve müsaitlik saatleriyle sisteme eklenir.
- Hayvan sahipleri üye olup birden fazla evcil hayvan kaydedebilir; tür, ırk, doğum tarihi, kilo ve aşı kayıtları tutulur.
- Randevular hekim müsaitliği ve hizmet süresi dikkate alınarak çakışma kontrolüyle oluşturulur, "Bekliyor" durumunda başlar ve Admin ya da ilgili veteriner tarafından onaylanır veya reddedilir.
- Tamamlanan randevular için hekim muayene notu girer.
- REST API üzerinden LINQ sorgularıyla raporlama yapılır (DTO ve doğru HTTP durum kodları ile).
- Uygulamanın işlevleri bir MCP (Model Context Protocol) sunucusu üzerinden yapay zekâ asistanlarına araç olarak sunulur.

## Kullanılan Teknolojiler

- ASP.NET Core MVC (.NET 10 LTS), C#
- Entity Framework Core (Code First, Migration), LINQ
- SQLite
- ASP.NET Core Identity (rol bazlı yetkilendirme)
- ModelContextProtocol.AspNetCore (MCP C# SDK)
- Bootstrap 5, HTML5, CSS3, JavaScript, jQuery

## Roller

| Rol | Yetkiler |
|-----|----------|
| Admin | Klinik, hizmet, veteriner ve tüm randevuların yönetimi |
| Veteriner | Kendi randevularını onaylama/reddetme, muayene notu girme |
| Üye | Evcil hayvan kaydı, aşı takibi, randevu alma |

## Proje Yapısı

```
VetKlinik.slnx
src/
  VetKlinik.Web/        ASP.NET Core MVC uygulaması
```

## Çalıştırma

Gereksinim: [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)

```bash
cd src/VetKlinik.Web
dotnet tool install --global dotnet-ef   # yüklü değilse
dotnet ef database update
dotnet run
```

Veritabanı (SQLite) proje klasöründe `vetklinik.db` olarak oluşturulur ve depoya eklenmez.
