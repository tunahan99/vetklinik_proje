# VetKlinik – Veteriner Kliniği Randevu ve Hasta Takip Sistemi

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
| Admin | Klinik, hizmet, veteriner yönetimi; tüm randevuları onaylama/reddetme |
| Veteriner | Kendi randevularını onaylama/reddetme, muayene notu girme |
| Üye | Evcil hayvan kaydı, aşı takibi, randevu alma |

Uygulama ilk çalıştığında roller ve aşağıdaki hesaplar otomatik oluşturulur. Siteden üye olan herkes **Üye** rolüne eklenir.

| Rol | E-posta | Şifre |
|-----|---------|-------|
| Admin | ogrencinumarasi@sakarya.edu.tr | sau |
| Veteriner | veteriner@vetklinik.com | vet123 |

## Veritabanı Modeli

```mermaid
erDiagram
    ApplicationUser ||--o{ EvcilHayvan : "sahibidir"
    ApplicationUser |o--o| Veteriner : "hesabı"
    Klinik ||--o{ Hizmet : "sunar"
    Klinik ||--o{ Veteriner : "çalıştırır"
    Veteriner }o--o{ Uzmanlik : "VeterinerUzmanliklari"
    Veteriner }o--o{ Hizmet : "VeterinerHizmetleri"
    Veteriner ||--o{ VeterinerMusaitlik : "müsaitlik"
    EvcilHayvan ||--o{ AsiKaydi : "aşı kayıtları"
    EvcilHayvan ||--o{ Randevu : ""
    Veteriner ||--o{ Randevu : ""
    Hizmet ||--o{ Randevu : ""

    Klinik {
        int Id
        string Ad
        string Adres
        TimeOnly AcilisSaati
        TimeOnly KapanisSaati
    }
    Hizmet {
        int Id
        string Ad
        int SureDakika
        decimal Ucret
        int KlinikId
    }
    Veteriner {
        int Id
        string Ad
        string Soyad
        int KlinikId
        string KullaniciId
    }
    VeterinerMusaitlik {
        int Id
        int VeterinerId
        DayOfWeek Gun
        TimeOnly BaslangicSaati
        TimeOnly BitisSaati
    }
    EvcilHayvan {
        int Id
        string Ad
        HayvanTuru Tur
        string Irk
        DateOnly DogumTarihi
        decimal Kilo
        string SahipId
    }
    AsiKaydi {
        int Id
        int EvcilHayvanId
        string AsiAdi
        DateOnly YapilmaTarihi
        DateOnly SonrakiDozTarihi
    }
    Randevu {
        int Id
        int EvcilHayvanId
        int VeterinerId
        int HizmetId
        DateTime BaslangicZamani
        DateTime BitisZamani
        decimal Ucret
        RandevuDurumu Durum
        string MuayeneNotu
    }
```

- **Randevu durumu:** Bekliyor → Onaylandı / Reddedildi → Tamamlandı (veya İptal Edildi)
- Randevuda hizmetin o anki **süre ve ücreti** saklanır; hizmet fiyatı sonradan değişse de geçmiş kayıtlar bozulmaz.
- Geçmiş randevusu olan hekim veya hizmet silinemez (`Restrict`); evcil hayvan silinirse aşı kayıtları da silinir (`Cascade`).

## Proje Yapısı

```
VetKlinik.slnx
src/VetKlinik.Web/
  Areas/Admin/          Admin paneli (Klinik, Hizmet, Veteriner yönetimi)
  Areas/Identity/       Türkçe kayıt / giriş sayfaları
  Controllers/          Üye tarafı (Evcil Hayvan, Aşı Kaydı)
  Data/                 DbContext, migration'lar, başlangıç verisi
  Models/               Entity sınıfları ve enum'lar
  Services/             İş kuralları (MVC, REST API ve MCP ortak kullanır)
  ViewModels/           Form modelleri
  Views/                Razor görünümleri
```

### Yetkilendirme

Yetki kontrolü servis katmanında yapılır (`Services/EvcilHayvanServisi.cs`). Üye yalnızca kendi hayvanlarını, veteriner yalnızca kendisinden randevu alınmış hayvanları, admin ise tüm kayıtları görebilir. Adres çubuğunda id değiştirilerek başka bir üyenin kaydı istendiğinde **404 Bulunamadı** döner.

### Randevu Kuralları

Randevu kuralları `Services/RandevuServisi.cs` içinde tek yerde uygulanır:

1. Evcil hayvan randevuyu alan üyeye ait olmalıdır.
2. Seçilen hekim seçilen hizmeti verebiliyor olmalıdır.
3. Randevu geçmiş bir zamana alınamaz.
4. Randevu, **hizmet süresi dahil** kliniğin çalışma saatleri ve hekimin o günkü müsaitlik aralığı içinde kalmalıdır.
5. Hekimin bekleyen / onaylanmış randevularıyla çakışmamalıdır (`A.başlangıç < B.bitiş && B.başlangıç < A.bitiş`).
6. Aynı hayvanın aynı saatte başka bir randevusu olmamalıdır.

Kural ihlalinde kullanıcıya nedeni açıklanır ve aynı gün için uygun alternatif saatler önerilir. Randevu **Bekliyor** durumunda oluşturulur; hizmetin o anki süre ve ücreti randevuya kopyalanır.

### Randevu Onay Akışı

```
Bekliyor ──► Onaylandı ──► Tamamlandı (hekim muayene notu girer)
   │             │
   ├─► Reddedildi (red nedeni sahibine gösterilir)
   └─────────────┴─► İptal Edildi (hayvan sahibi, randevu saatinden önce)
```

- **Onay / red:** Admin veya randevunun kendi veteriner hekimi. Başka bir hekim randevuyu göremez (404).
- **Muayene notu:** Yalnızca randevunun hekimi, randevu saati geldikten sonra girer; ilk not girildiğinde randevu *Tamamlandı* olur.
- Reddedilen ve iptal edilen randevular çakışma hesabından çıkar, saat tekrar boşa çıkar.
- Veteriner hekimler giriş yaptığında **Veteriner Paneli**ne yönlendirilir: onay bekleyen talepler, bugünkü randevular, muayene notu bekleyenler ve önümüzdeki 7 gün.

## Çalıştırma

Gereksinim: [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)

```bash
cd src/VetKlinik.Web
dotnet run
```

Veritabanı (SQLite) ilk çalıştırmada migration'lar uygulanarak proje klasöründe `vetklinik.db` olarak oluşturulur ve depoya eklenmez.
