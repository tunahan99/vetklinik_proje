using System.ComponentModel;
using System.Globalization;
using Microsoft.EntityFrameworkCore;
using ModelContextProtocol.Server;
using VetKlinik.Web.Data;
using VetKlinik.Web.Dtos;
using VetKlinik.Web.Models;
using VetKlinik.Web.Models.Enums;
using VetKlinik.Web.Services;

namespace VetKlinik.Web.Mcp;

// MCP istemcisine (Claude Desktop, VS Code, MCP Inspector) sunulan araçlar.
// /mcp ucu kişisel API anahtarıyla korunur; her araç yalnızca anahtar sahibinin yetkisi kadar veri görür.
// İş kuralları REST API ve MVC ile aynı servis katmanından gelir.
[McpServerToolType]
public class VetKlinikAraclari(
    IHttpContextAccessor httpContextAccessor,
    ApplicationDbContext db,
    IEvcilHayvanServisi hayvanServisi,
    IRandevuServisi randevuServisi)
{
    private KullaniciKapsami Kapsam =>
        (httpContextAccessor.HttpContext?.User
            ?? throw new InvalidOperationException("İstek bağlamı bulunamadı.")).Kapsam();

    [McpServerTool(Name = "hizmetleri_listele", Title = "Hizmetleri listele", ReadOnly = true, Idempotent = true)]
    [Description("Klinikte verilen hizmetleri; id, süre (dakika) ve ücret (TL) bilgileriyle listeler. Randevu alırken gereken hizmetId buradan bulunur.")]
    public async Task<List<HizmetDto>> HizmetleriListele()
    {
        var hizmetler = await db.Hizmetler.Include(h => h.Klinik).AsNoTracking().OrderBy(h => h.Ad).ToListAsync();
        return hizmetler.Select(h => h.ToDto()).ToList();
    }

    [McpServerTool(Name = "evcil_hayvanlarim", Title = "Evcil hayvanlarım", ReadOnly = true, Idempotent = true)]
    [Description("Kullanıcının erişebildiği evcil hayvanları listeler (üye: kendi hayvanları, veteriner: kendi hastaları, admin: tümü).")]
    public async Task<List<EvcilHayvanDto>> EvcilHayvanlarim()
    {
        var hayvanlar = await hayvanServisi.ListeleAsync(Kapsam);
        return hayvanlar.Select(h => h.ToDto()).ToList();
    }

    [McpServerTool(Name = "uygun_saatler", Title = "Uygun randevu saatleri", ReadOnly = true, Idempotent = true)]
    [Description("Belirtilen gün ve hizmet için hekimlerin boş başlangıç saatlerini döndürür. Hekimin çalışma saatleri, klinik saatleri ve mevcut randevular hesaba katılır.")]
    public async Task<object> UygunSaatler(
        [Description("Hizmet id'si (hizmetleri_listele aracından)")] int hizmetId,
        [Description("Tarih, yyyy-MM-dd biçiminde (örn. 2026-12-21)")] string tarih,
        [Description("İsteğe bağlı: yalnızca bu hekimin saatleri")] int? veterinerId = null)
    {
        if (!DateOnly.TryParseExact(tarih, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var gun))
        {
            return Hata("Tarih yyyy-MM-dd biçiminde olmalıdır.");
        }
        if (gun < DateOnly.FromDateTime(DateTime.Today))
        {
            return Hata("Geçmiş bir tarih için uygun saat sorgulanamaz.");
        }

        var hizmet = await db.Hizmetler.AsNoTracking().FirstOrDefaultAsync(h => h.Id == hizmetId);
        if (hizmet is null)
        {
            return Hata($"{hizmetId} numaralı hizmet bulunamadı.");
        }

        var hekimler = await randevuServisi.UygunSaatlerAsync(hizmetId, gun, veterinerId);
        return new UygunHekimlerYanitDto(
            hizmet.Id, hizmet.Ad, hizmet.SureDakika, gun,
            hekimler
                .Where(h => h.Saatler.Count > 0)
                .Select(h => new UygunHekimDto(h.VeterinerId, h.AdSoyad, h.Uzmanliklar, h.Saatler.Select(s => s.ToString("HH:mm")).ToList()))
                .ToList());
    }

    [McpServerTool(Name = "asi_takvimi", Title = "Aşı takvimi", ReadOnly = true, Idempotent = true)]
    [Description("Adı verilen evcil hayvanın geçmiş aşılarını ve sonraki doz tarihlerini (gecikmiş / yaklaşıyor / planlandı) döndürür.")]
    public async Task<object> AsiTakvimi(
        [Description("Evcil hayvanın adı (büyük/küçük harf duyarsız)")] string hayvanAdi)
    {
        var kapsam = Kapsam;
        var hayvan = await hayvanServisi.AdaGoreBulAsync(hayvanAdi, kapsam);
        if (hayvan is null)
        {
            return Hata($"'{hayvanAdi}' adında erişebildiğiniz bir evcil hayvan bulunamadı.");
        }

        var takvim = await hayvanServisi.AsiTakvimiAsync(hayvan.Id, kapsam);
        return takvim is null ? Hata("Aşı takvimi bulunamadı.") : takvim.ToDto();
    }

    [McpServerTool(Name = "randevu_olustur", Title = "Randevu oluştur", ReadOnly = false, Destructive = false, Idempotent = false)]
    [Description("Kullanıcının evcil hayvanı için randevu talebi oluşturur (durum: Bekliyor, hekim onayı gerekir). Saat doluysa nedeni ve aynı gün için alternatif saatleri döndürür. Yalnızca Üye rolündeki kullanıcılar randevu alabilir.")]
    public async Task<object> RandevuOlustur(
        [Description("Evcil hayvanın adı")] string hayvanAdi,
        [Description("Hizmet id'si")] int hizmetId,
        [Description("Veteriner id'si (uygun_saatler aracından)")] int veterinerId,
        [Description("Tarih, yyyy-MM-dd biçiminde")] string tarih,
        [Description("Başlangıç saati, HH:mm biçiminde (örn. 10:30)")] string saat,
        [Description("İsteğe bağlı: hekime iletilecek not")] string? not = null)
    {
        var kullanici = httpContextAccessor.HttpContext!.User;
        if (!kullanici.IsInRole(Roller.Uye))
        {
            return Hata("Randevu yalnızca Üye hesaplarıyla alınabilir.");
        }

        if (!DateOnly.TryParseExact(tarih, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var gun))
        {
            return Hata("Tarih yyyy-MM-dd biçiminde olmalıdır.");
        }
        if (!TimeOnly.TryParseExact(saat, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var baslangic))
        {
            return Hata("Saat HH:mm biçiminde olmalıdır.");
        }
        if (not?.Length > 500)
        {
            return Hata("Not en fazla 500 karakter olabilir.");
        }

        var kapsam = kullanici.Kapsam();
        var hayvan = await hayvanServisi.AdaGoreBulAsync(hayvanAdi, kapsam);
        if (hayvan is null || hayvan.SahipId != kapsam.KullaniciId)
        {
            return Hata($"'{hayvanAdi}' adında size ait bir evcil hayvan bulunamadı.");
        }

        var sonuc = await randevuServisi.OlusturAsync(
            new RandevuTalebi(hayvan.Id, hizmetId, veterinerId, gun.ToDateTime(baslangic), not), kapsam);

        if (!sonuc.Basarili)
        {
            return new
            {
                basarili = false,
                neden = sonuc.Hata,
                alternatifSaatler = sonuc.AlternatifSaatler.Select(s => s.ToString("HH:mm")).ToList()
            };
        }

        var randevu = await randevuServisi.GetirAsync(sonuc.Randevu!.Id, kapsam);
        return new { basarili = true, randevu = randevu!.ToDto() };
    }

    [McpServerTool(Name = "randevularim", Title = "Randevularım", ReadOnly = true, Idempotent = true)]
    [Description("Kullanıcının randevularını listeler. İsteğe bağlı durum filtresi: Bekliyor, Onaylandi, Reddedildi, Tamamlandi, IptalEdildi.")]
    public async Task<object> Randevularim(
        [Description("İsteğe bağlı durum filtresi")] RandevuDurumu? durum = null)
    {
        var randevular = await randevuServisi.ListeleAsync(Kapsam, durum);
        return randevular.Select(r => r.ToDto()).ToList();
    }

    private static object Hata(string mesaj) => new { basarili = false, neden = mesaj };
}
