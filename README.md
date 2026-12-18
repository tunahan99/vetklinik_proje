# VetKlinik – Veteriner Kliniği Randevu ve Hasta Takip Sistemi

| | |
|---|---|
| **Öğrenci Numarası** | B251210385 |
| **Ad Soyad** | Tunahan Salih Kostak |
| **Ders Grubu** | 1. Öğretim B |
| **GitHub** | https://github.com/tunahan99/vetklinik_proje |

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
| Admin | b251210385@sakarya.edu.tr | sau |
| Veteriner | veteriner@vetklinik.com | vet123 |
| Veteriner | elif.demir@vetklinik.com | vet123 |
| Veteriner | burak.sahin@vetklinik.com | vet123 |
| Üye | uye@vetklinik.com | uye123 |

Örnek veriler:

| Hekim | Uzmanlık | Çalışma Saatleri |
|-------|----------|------------------|
| Ayşe Yılmaz | Küçük Hayvan, Dermatoloji | Pzt–Cum 09:00–17:00 |
| Elif Demir | Egzotik Hayvan, Küçük Hayvan | Sal, Çar, Per, Cmt 10:00–18:00 |
| Burak Şahin | Cerrahi, Diş Hekimliği, Dahiliye | Pzt, Çar, Cum 08:30–16:30 |

Örnek üyenin (Can Arslan) iki evcil hayvanı vardır: **Fıstık** (Fransız Bulldog) ve **Duman** (Tekir kedi). Aşı kayıtları da eklidir; Fıstık'ın kuduz aşısı yaklaştığı için ana sayfada aşı hatırlatıcısı görünür.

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
    ApplicationUser ||--o{ ApiAnahtari : "kişisel anahtar"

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
    ApiAnahtari {
        int Id
        string KullaniciId
        string Ad
        string Onek
        string AnahtarOzeti "SHA-256"
        DateTime SonKullanimTarihi
    }
```

- **Randevu durumu:** Bekliyor → Onaylandı / Reddedildi → Tamamlandı (veya İptal Edildi)
- Randevuda hizmetin o anki **süre ve ücreti** saklanır; hizmet fiyatı sonradan değişse de geçmiş kayıtlar bozulmaz.
- Geçmiş randevusu olan hekim veya hizmet silinemez (`Restrict`); evcil hayvan silinirse aşı kayıtları da silinir (`Cascade`).

## Proje Yapısı

```
VetKlinik.slnx
docs/ekran-goruntuleri/  README ekran görüntüleri
docs/ornek-fotograflar/  Fotoğraf yüklemeyi denemek için örnek hayvan fotoğrafları
src/VetKlinik.Web/
  Areas/Admin/          Admin paneli (Klinik, Hizmet, Veteriner yönetimi)
  Areas/Identity/       Türkçe kayıt / giriş sayfaları
  Areas/Veteriner/      Veteriner paneli
  Auth/                 API anahtarı ile kimlik doğrulama (Bearer)
  Controllers/          Üye tarafı (Evcil Hayvan, Aşı Kaydı, Randevu, Profil)
  Controllers/Api/      REST API
  Dtos/                 API veri transfer nesneleri
  Helpers/              Para biçimi, SVG simgeler, hayvan yüzleri vb. yardımcılar
  Mcp/                  MCP sunucusu araçları
  Data/                 DbContext, migration'lar, başlangıç verisi
  Models/               Entity sınıfları ve enum'lar
  Services/             İş kuralları (MVC, REST API ve MCP ortak kullanır)
  ViewComponents/       Sayfa altı klinik bilgisi
  ViewModels/           Form modelleri
  Views/                Razor görünümleri
  wwwroot/css/site.css  Sayfa düzeni, fotoğraflı bölümler ve hayvan animasyonları
  wwwroot/img/          Ana sayfa, tür ve örnek hayvan görselleri
  wwwroot/lib/          Bootstrap, Sketchy teması, jQuery
  wwwroot/js/site.js    Arayüz yardımcıları (çift gönderim engeli, karakter sayacı vb.)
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
- Randevu kaydını **kalıcı olarak silme** yalnızca Admin'e açıktır; üye iptal eder, hekim reddeder, böylece geçmiş kayıtlar korunur.
- Veteriner hekimler giriş yaptığında **Veteriner Paneli**ne yönlendirilir: onay bekleyen talepler, bugünkü randevular, muayene notu bekleyenler ve önümüzdeki 7 gün.

## Arayüz

- **Tema:** [Bootswatch Sketchy](https://bootswatch.com/sketchy/) (Bootstrap 5, MIT lisansı). El çizimi kenarlıklar ve el yazısı yazı tipleriyle samimi bir görünüm sağlar. Sayfa düzeni (`wwwroot/css/site.css`) renkleri temadan (`--bs-primary` vb.) aldığı için tema tek bir dosya değiştirilerek değiştirilebilir.
- **Hayvan görselleri:** Fotoğrafı yüklenmemiş evcil hayvanlarda türüne uygun temsili bir fotoğraf gösterilir (kedi, köpek, kuş, tavşan, kemirgen, sürüngen). Ana sayfa ve giriş sayfalarında da fotoğraflı bölümler vardır.
- **Gülümseyen hayvanlar:** Evcil hayvan kartının üzerine gelindiğinde fotoğraf kıpırdar, köşeden türe özel el çizimi bir yüz çıkar; göz kırpar, gülümser, "Miyav!" / "Hav hav!" der ve kalpler uçuşur. Yüzler satır içi SVG olarak çizilir (`Helpers/HayvanYuzu.cs`), hareketler yalnızca CSS ile yapılır; "hareketi azalt" tercihi olan kullanıcılarda kapatılır.
- **Ana sayfa:** Klinik bilgileri ve o anki açık/kapalı durumu, hizmetler ve hekimler veritabanından listelenir. Üye giriş yaptığında **sıradaki randevusu** ve 30 gün içinde yapılması gereken ya da geciken **aşı hatırlatıcıları** gösterilir; hizmet kartlarından o hizmet seçili olarak randevu formuna geçilir.
- **Profilim:** Kullanıcı ad, soyad, telefon bilgisini ve şifresini değiştirebilir. Identity hata mesajları Türkçedir (`Auth/TurkceIdentityHatalari.cs`).
- **Küçük kolaylıklar:** Aktif menü vurgusu, başarı mesajlarının kendiliğinden kapanması, form gönderilirken düğmenin kilitlenmesi (çift kayıt engeli), metin alanlarında karakter sayacı, sayfa başına dön düğmesi, Türkçe 404 / 403 / 500 sayfaları, mobil uyumlu menü.

### Kullanılan hazır kaynaklar

| Kaynak | Kullanıldığı yer | Lisans |
|---|---|---|
| [Bootswatch Sketchy 5.3.3](https://bootswatch.com/sketchy/) | Tema (`wwwroot/lib/bootswatch-sketchy/`) | MIT |
| [Unsplash](https://unsplash.com) fotoğrafları | `wwwroot/img/`, `docs/ornek-fotograflar/` | [Unsplash Lisansı](https://unsplash.com/license) (ücretsiz kullanım) |

`docs/ornek-fotograflar/` klasöründeki fotoğraflar, uygulamada evcil hayvan fotoğrafı yükleme özelliğini denemek içindir.

## REST API

API controller'ları `Controllers/Api/` klasöründedir. Entity yerine `Dtos/` altındaki **DTO**'lar döndürülür; hatalar RFC 7807 **ProblemDetails** biçimindedir. İş kuralları MVC ekranlarıyla aynı servis katmanından gelir.

Geliştirme ortamında etkileşimli dokümantasyon: **`/scalar`** (OpenAPI dokümanı: `/openapi/v1.json`).

| Metot | Uç Nokta | Yetki | Açıklama | Kodlar |
|-------|----------|-------|----------|--------|
| GET | `/api/hizmetler` | Herkes | Hizmetler, süre ve ücretleri | 200 |
| GET | `/api/veterinerler?uzmanlikId=&hizmetId=&arama=` | Herkes | Tüm hekimler (LINQ ile filtre) | 200 |
| GET | `/api/veterinerler/{id}` | Herkes | Hekim detayı, hizmetleri, müsaitliği | 200, 404 |
| GET | `/api/veterinerler/uygun?hizmetId=&tarih=` | Herkes | Belirli tarihte, seçilen hizmet için boş saati olan hekimler | 200, 400, 404 |
| GET | `/api/evcilhayvanlar` | Giriş | Kullanıcının evcil hayvanları | 200, 401 |
| GET | `/api/evcilhayvanlar/{id}/asilar` | Giriş | Aşı geçmişi ve yaklaşan aşılar | 200, 401, 404 |
| GET | `/api/randevular?durum=` | Giriş | Kullanıcının randevuları | 200, 401 |
| GET | `/api/randevular/{id}` | Giriş | Randevu detayı | 200, 401, 404 |
| POST | `/api/randevular` | Üye | Randevu oluşturur (*Bekliyor*) | 201, 400, 401, 403 |
| GET | `/api/raporlar/hizmetler?baslangic=&bitis=` | Admin | Hizmet türüne göre randevu sayısı ve ciro | 200, 400, 401, 403 |

> API isteklerinde oturum yoksa giriş sayfasına yönlendirilmez, **401** döner; yetki yoksa **403** döner. Başka bir üyenin kaydı istendiğinde **404** döner.
>
> REST API tarayıcı oturumu (çerez) dışında kişisel API anahtarıyla da çağrılabilir: `Authorization: Bearer vk_...` (bkz. [MCP Sunucusu](#mcp-sunucusu)).

### Örnek: Randevu oluşturma

```http
POST /api/randevular
Content-Type: application/json

{
  "evcilHayvanId": 1,
  "hizmetId": 1,
  "veterinerId": 1,
  "baslangic": "2026-12-21T10:00:00",
  "sahipNotu": "Kulağını kaşıyor"
}
```

```http
HTTP/1.1 201 Created
Location: /api/randevular/1

{
  "id": 1,
  "evcilHayvan": "Pamuk",
  "hizmet": "Genel Muayene",
  "veteriner": "Ayşe Yılmaz",
  "baslangic": "2026-12-21T10:00:00",
  "bitis": "2026-12-21T10:30:00",
  "sureDakika": 30,
  "ucret": 750,
  "durum": "Bekliyor",
  "sahipNotu": "Kulağını kaşıyor",
  "redNedeni": null,
  "muayeneNotu": null
}
```

Aynı hekime 10:15'te ikinci bir randevu istenirse:

```http
HTTP/1.1 400 Bad Request
Content-Type: application/problem+json

{
  "title": "Randevu oluşturulamadı",
  "status": 400,
  "detail": "Ayşe Yılmaz 10:00-10:30 saatleri arasında başka bir randevuda. Seçtiğiniz 10:15-10:45 aralığı bu randevuyla çakışıyor.",
  "alternatifSaatler": ["09:00", "09:15", "09:30", "10:30", "10:45", "11:00", "..."]
}
```

### Örnek: Aşı takvimi

```http
GET /api/evcilhayvanlar/1/asilar
```

```json
{
  "evcilHayvanId": 1,
  "evcilHayvan": "Pamuk",
  "gecmis": [
    { "id": 2, "asiAdi": "Karma", "yapilmaTarihi": "2026-11-01", "sonrakiDozTarihi": "2027-11-01", "notlar": null },
    { "id": 1, "asiAdi": "Kuduz", "yapilmaTarihi": "2025-12-20", "sonrakiDozTarihi": "2026-12-20", "notlar": null }
  ],
  "sonrakiDozlar": [
    { "asiAdi": "Kuduz", "sonrakiDozTarihi": "2026-12-20", "kalanGun": 4, "durum": "Yaklasiyor" },
    { "asiAdi": "Karma", "sonrakiDozTarihi": "2027-11-01", "kalanGun": 320, "durum": "Planlandi" }
  ]
}
```

### Örnek: Hizmet raporu (LINQ `GroupBy` / `Sum`)

```http
GET /api/raporlar/hizmetler?baslangic=2026-12-01&bitis=2026-12-31
```

```json
{
  "baslangic": "2026-12-01",
  "bitis": "2026-12-31",
  "toplamRandevu": 4,
  "toplamGerceklesenCiro": 750,
  "toplamBeklenenCiro": 1950,
  "hizmetler": [
    { "hizmetId": 1, "hizmet": "Genel Muayene", "toplamRandevu": 2, "bekleyen": 0, "onaylanan": 1, "tamamlanan": 1, "reddedilenVeIptal": 0, "gerceklesenCiro": 750, "beklenenCiro": 750 },
    { "hizmetId": 2, "hizmet": "Aşı Uygulaması", "toplamRandevu": 1, "bekleyen": 0, "onaylanan": 0, "tamamlanan": 0, "reddedilenVeIptal": 1, "gerceklesenCiro": 0, "beklenenCiro": 0 },
    { "hizmetId": 5, "hizmet": "Tıraş ve Bakım", "toplamRandevu": 1, "bekleyen": 0, "onaylanan": 1, "tamamlanan": 0, "reddedilenVeIptal": 0, "gerceklesenCiro": 0, "beklenenCiro": 1200 }
  ]
}
```

*Gerçekleşen ciro* tamamlanan randevuların, *beklenen ciro* onaylanmış veya onay bekleyen randevuların ücret toplamıdır. Gruplama ve toplama veritabanında (SQL `GROUP BY` / `SUM`) yapılır (`Services/RaporServisi.cs`).

## MCP Sunucusu

Uygulama, resmî C# SDK'sı (`ModelContextProtocol.AspNetCore`) ile bir **MCP (Model Context Protocol) sunucusu** da barındırır. Claude Desktop, VS Code veya MCP Inspector gibi bir MCP istemcisi bu sunucuya bağlanarak klinik verisini sorgulayabilir ve randevu oluşturabilir.

- **Adres:** `http://localhost:5224/mcp` (Streamable HTTP, *stateless*)
- **Kimlik doğrulama:** Kişisel API anahtarı, `Authorization: Bearer vk_...` başlığıyla
- **Kod:** `Mcp/VetKlinikAraclari.cs` (araçlar), `Auth/ApiAnahtariKimlikDogrulama.cs` (Bearer doğrulama), `Services/ApiAnahtariServisi.cs`

Araçlar REST API ve MVC ile **aynı servis katmanını** kullanır; bu yüzden randevu kuralları ve veri erişim sınırları üç arayüzde de aynıdır.

### Araçlar

| Araç | Tür | Parametreler | Açıklama |
|------|-----|--------------|----------|
| `hizmetleri_listele` | Okuma | – | Hizmetler, süre ve ücretleri (hizmetId burada bulunur) |
| `evcil_hayvanlarim` | Okuma | – | Kullanıcının erişebildiği evcil hayvanlar |
| `uygun_saatler` | Okuma | `hizmetId`, `tarih` (yyyy-MM-dd), `veterinerId?` | Seçilen gün ve hizmet için hekimlerin boş saatleri |
| `asi_takvimi` | Okuma | `hayvanAdi` | Hayvanın aşı geçmişi ve sonraki dozları (Gecikti / Yaklaşıyor / Planlandı) |
| `randevu_olustur` | **Yazma** | `hayvanAdi`, `hizmetId`, `veterinerId`, `tarih`, `saat` (HH:mm), `not?` | Randevu talebi oluşturur (*Bekliyor*); saat doluysa neden ve alternatif saatler döner |
| `randevularim` | Okuma | `durum?` | Kullanıcının randevuları |

Araçlar MCP açıklamalarıyla (`readOnlyHint`, `idempotentHint`) işaretlenmiştir; `randevu_olustur` veri yazan tek araçtır.

### Güvenlik

- Her kullanıcı **API Anahtarlarım** sayfasından (üst menü) kendi anahtarını oluşturur. Anahtar yalnızca oluşturulduğu anda bir kez gösterilir.
- Veritabanında anahtarın kendisi değil, **SHA-256 özeti** saklanır. Anahtar silindiği anda o anahtarı kullanan istemcilerin erişimi kapanır.
- MCP araçları anahtar sahibinin **rolü ve verisiyle** sınırlıdır: üye yalnızca kendi hayvanlarını ve randevularını görür, başka bir üyenin hayvanının adını yazsa bile "bulunamadı" yanıtı alır. Randevuyu yalnızca **Üye** rolü oluşturabilir.
- `/mcp` ucu yalnızca API anahtarıyla çağrılabilir; anahtarsız veya geçersiz anahtarlı istekler **401** alır. Yeni anahtar yalnızca tarayıcı oturumuyla üretilebilir.

### İstemci yapılandırması

**VS Code** (`.vscode/mcp.json`):

```json
{
  "servers": {
    "vetklinik": {
      "type": "http",
      "url": "http://localhost:5224/mcp",
      "headers": { "Authorization": "Bearer <API anahtarınız>" }
    }
  }
}
```

**Claude Desktop** (`claude_desktop_config.json`, HTTP sunucusunu `mcp-remote` köprüsüyle bağlar):

```json
{
  "mcpServers": {
    "vetklinik": {
      "command": "npx",
      "args": ["-y", "mcp-remote", "http://localhost:5224/mcp",
               "--header", "Authorization:Bearer <API anahtarınız>"]
    }
  }
}
```

**MCP Inspector** (arayüz): `npx @modelcontextprotocol/inspector@0.17.2` komutu tarayıcıda Inspector'ı açar.

1. **Transport Type:** `Streamable HTTP`, **URL:** `http://localhost:5224/mcp`
2. **Connection Type:** `Direct`. Tarayıcı sunucuya doğrudan bağlanır; geliştirme ortamında `/mcp` ucu yalnızca Inspector'ın adresine (`http://localhost:6274`) CORS izni verir.
3. **Authentication → Custom Headers:** `Authorization` satırının değerine `Bearer <API anahtarınız>` yazılır ve soldaki anahtar düğmesi **açılır** (kapalıyken başlık gönderilmez).
4. **Connect → Tools → List Tools**, ardından bir araç seçilip **Run Tool**.

> Not: Inspector 0.17.2'nin `Via Proxy` modu, sunucunun olay akışı (SSE) biçimindeki yanıtlarını Node.js 24 ile iletirken çökebiliyor ("Controller is already closed"). Bu nedenle `Direct` modu önerilir.

**MCP Inspector** (komut satırı):

```bash
npx @modelcontextprotocol/inspector@0.17.2 --cli http://localhost:5224/mcp --transport http \
  --header "Authorization: Bearer <API anahtarınız>" \
  --method tools/call --tool-name uygun_saatler --tool-arg hizmetId=1 --tool-arg tarih=2026-12-21
```

### Örnek: `randevu_olustur` çağrısı

İstek (JSON-RPC):

```json
{
  "jsonrpc": "2.0", "id": 1, "method": "tools/call",
  "params": {
    "name": "randevu_olustur",
    "arguments": { "hayvanAdi": "Pamuk", "hizmetId": 1, "veterinerId": 1,
                   "tarih": "2026-12-21", "saat": "10:00", "not": "MCP ile alındı" }
  }
}
```

Aracın döndürdüğü sonuç:

```json
{
  "basarili": true,
  "randevu": {
    "id": 1,
    "evcilHayvan": "Pamuk",
    "hizmet": "Genel Muayene",
    "veteriner": "Ayşe Yılmaz",
    "baslangic": "2026-12-21T10:00:00",
    "bitis": "2026-12-21T10:30:00",
    "sureDakika": 30,
    "ucret": 750,
    "durum": "Bekliyor",
    "sahipNotu": "MCP ile alındı",
    "redNedeni": null,
    "muayeneNotu": null
  }
}
```

**MCP Inspector'dan `asi_takvimi` çağrısı** (bağlantı, araç listesi ve sonuç):

![MCP Inspector ile asi_takvimi çağrısı](docs/ekran-goruntuleri/14-mcp-istemci.png)

Aynı hekime çakışan bir saat istendiğinde:

```json
{
  "basarili": false,
  "neden": "Ayşe Yılmaz 10:00-10:30 saatleri arasında başka bir randevuda. Seçtiğiniz 10:15-10:45 aralığı bu randevuyla çakışıyor.",
  "alternatifSaatler": ["09:00", "09:15", "09:30", "10:30", "10:45", "11:00", "..."]
}
```

## Ekran Görüntüleri

Ekran görüntüleri örnek verilerle alınmıştır (üye: Zeynep Demir; hekimler: Ayşe Yılmaz, Mehmet Kaya).

### Ana sayfa ve giriş

Ana sayfadaki hizmetler ve hekimler veritabanından listelenir. Butonlar kullanıcının rolüne göre değişir.

![Ana sayfa](docs/ekran-goruntuleri/01-ana-sayfa.png)

![Giriş](docs/ekran-goruntuleri/02-giris.png)

Üye giriş yaptığında ana sayfada sıradaki randevusunu ve aşı hatırlatıcılarını görür:

![Üye ana sayfası](docs/ekran-goruntuleri/15-uye-ana-sayfa.png)

### Admin

Admin panelinde özet kartlar ve seçilen tarih aralığı için hizmet raporu (LINQ `GroupBy` / `Sum`) yer alır.

![Admin paneli](docs/ekran-goruntuleri/03-admin-paneli.png)

Hekim detayında uzmanlıklar, verdiği hizmetler ve haftalık müsaitlik saatleri yönetilir.

![Veteriner detay ve müsaitlik](docs/ekran-goruntuleri/04-admin-veteriner-detay.png)

### Üye: evcil hayvanlar ve aşı takvimi

![Evcil hayvanlarım](docs/ekran-goruntuleri/05-evcil-hayvanlarim.png)

![Aşı takvimi](docs/ekran-goruntuleri/06-asi-takvimi.png)

Kartın üzerine gelindiğinde hayvan gülümser:

![Hayvan kartı animasyonu](docs/ekran-goruntuleri/17-hayvan-animasyonu.gif)

### Üye: randevu alma

Hizmet ve tarih seçildiğinde hekimlerin boş saatleri jQuery ile (AJAX) getirilir.

![Randevu al](docs/ekran-goruntuleri/07-randevu-al.png)

Dolu bir saat seçildiğinde çakışma nedeni ve aynı gün için uygun saatler gösterilir.

![Randevu çakışması](docs/ekran-goruntuleri/08-randevu-cakisma.png)

![Randevularım](docs/ekran-goruntuleri/09-randevularim.png)

![Profilim](docs/ekran-goruntuleri/16-profil.png)

### Veteriner paneli

![Veteriner paneli](docs/ekran-goruntuleri/10-veteriner-paneli.png)

### API anahtarı, REST API dokümantasyonu ve hata sayfası

![API anahtarlarım](docs/ekran-goruntuleri/11-api-anahtarlari.png)

![Scalar REST API dokümantasyonu](docs/ekran-goruntuleri/12-rest-api-scalar.png)

![404 sayfası](docs/ekran-goruntuleri/13-hata-404.png)

## Çalıştırma

Gereksinim: [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)

```bash
cd src/VetKlinik.Web
dotnet run          # http://localhost:5224
```

Veritabanı (SQLite) ilk çalıştırmada migration'lar uygulanarak proje klasöründe `vetklinik.db` olarak oluşturulur ve depoya eklenmez.
