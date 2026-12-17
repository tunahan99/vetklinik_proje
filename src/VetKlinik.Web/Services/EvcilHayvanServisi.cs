using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Data;
using VetKlinik.Web.Models;
using VetKlinik.Web.Models.Enums;

namespace VetKlinik.Web.Services;

[System.Text.Json.Serialization.JsonConverter(typeof(System.Text.Json.Serialization.JsonStringEnumConverter))]
public enum AsiDurumu
{
    Tamamlandi,   // Sonraki doz yok
    Planlandi,    // Sonraki doz 30 günden daha ileride
    Yaklasiyor,   // Sonraki doz 30 gün içinde
    Gecikti       // Sonraki doz tarihi geçmiş
}

public static class AsiDurumlari
{
    public const int YaklasanGunSiniri = 30;

    public static AsiDurumu Hesapla(DateOnly? sonrakiDoz, DateOnly bugun) => sonrakiDoz switch
    {
        null => AsiDurumu.Tamamlandi,
        var t when t < bugun => AsiDurumu.Gecikti,
        var t when t <= bugun.AddDays(YaklasanGunSiniri) => AsiDurumu.Yaklasiyor,
        _ => AsiDurumu.Planlandi
    };

    public static string Metin(AsiDurumu durum) => durum switch
    {
        AsiDurumu.Gecikti => "Gecikti",
        AsiDurumu.Yaklasiyor => "Yaklaşıyor",
        AsiDurumu.Planlandi => "Planlandı",
        _ => "Tamamlandı"
    };

    public static string Renk(AsiDurumu durum) => durum switch
    {
        AsiDurumu.Gecikti => "danger",
        AsiDurumu.Yaklasiyor => "warning",
        AsiDurumu.Planlandi => "info",
        _ => "secondary"
    };
}

public sealed record AsiTakvimiSatiri(AsiKaydi Kayit, AsiDurumu Durum, int? KalanGun);

public sealed record AsiTakvimi(
    EvcilHayvan Hayvan,
    IReadOnlyList<AsiKaydi> Gecmis,
    IReadOnlyList<AsiTakvimiSatiri> SonrakiDozlar);

public interface IEvcilHayvanServisi
{
    Task<List<EvcilHayvan>> ListeleAsync(KullaniciKapsami kapsam, string? arama = null, HayvanTuru? tur = null);
    Task<EvcilHayvan?> GetirAsync(int id, KullaniciKapsami kapsam);
    Task<EvcilHayvan?> AdaGoreBulAsync(string ad, KullaniciKapsami kapsam);
    Task EkleAsync(EvcilHayvan hayvan, KullaniciKapsami kapsam);
    Task<bool> GuncelleAsync(EvcilHayvan guncel, KullaniciKapsami kapsam);
    Task<EvcilHayvan?> SilAsync(int id, KullaniciKapsami kapsam);

    Task<AsiKaydi?> AsiGetirAsync(int asiId, KullaniciKapsami kapsam);
    Task<bool> AsiEkleAsync(AsiKaydi asi, KullaniciKapsami kapsam);
    Task<bool> AsiGuncelleAsync(AsiKaydi guncel, KullaniciKapsami kapsam);
    Task<AsiKaydi?> AsiSilAsync(int asiId, KullaniciKapsami kapsam);
    Task<AsiTakvimi?> AsiTakvimiAsync(int hayvanId, KullaniciKapsami kapsam);
}

public class EvcilHayvanServisi(ApplicationDbContext db) : IEvcilHayvanServisi
{
    private static DateOnly Bugun => DateOnly.FromDateTime(DateTime.Today);

    // Yetki kuralı tek yerde: Admin tüm hayvanları, üye yalnızca kendi hayvanlarını görür.
    // Veteriner ise kendisinden randevu alınmış hayvanları görebilir.
    private IQueryable<EvcilHayvan> Erisilebilir(KullaniciKapsami kapsam)
    {
        var sorgu = db.EvcilHayvanlar.AsQueryable();
        if (kapsam.Yonetici)
        {
            return sorgu;
        }

        if (kapsam.Veteriner)
        {
            return sorgu.Where(h => h.SahipId == kapsam.KullaniciId
                                    || h.Randevular.Any(r => r.Veteriner!.KullaniciId == kapsam.KullaniciId));
        }

        return sorgu.Where(h => h.SahipId == kapsam.KullaniciId);
    }

    public async Task<List<EvcilHayvan>> ListeleAsync(KullaniciKapsami kapsam, string? arama = null, HayvanTuru? tur = null)
    {
        var sorgu = Erisilebilir(kapsam)
            .Include(h => h.Sahip)
            .Include(h => h.AsiKayitlari)
            .AsNoTracking();

        if (!string.IsNullOrWhiteSpace(arama))
        {
            var aranan = arama.Trim().ToLower();
            sorgu = sorgu.Where(h => h.Ad.ToLower().Contains(aranan)
                                     || (h.Irk != null && h.Irk.ToLower().Contains(aranan)));
        }

        if (tur.HasValue)
        {
            sorgu = sorgu.Where(h => h.Tur == tur);
        }

        return await sorgu.OrderBy(h => h.Ad).ToListAsync();
    }

    public Task<EvcilHayvan?> GetirAsync(int id, KullaniciKapsami kapsam) =>
        Erisilebilir(kapsam)
            .Include(h => h.Sahip)
            .Include(h => h.AsiKayitlari)
            .AsNoTracking()
            .FirstOrDefaultAsync(h => h.Id == id);

    public async Task<EvcilHayvan?> AdaGoreBulAsync(string ad, KullaniciKapsami kapsam)
    {
        // SQLite'ın lower() fonksiyonu Türkçe karakterleri (Ç, Ş, İ...) dönüştürmediği için
        // karşılaştırma bellekte Türkçe kültürle yapılır. Kullanıcının hayvan sayısı küçüktür.
        var hayvanlar = await Erisilebilir(kapsam).AsNoTracking().ToListAsync();
        return hayvanlar.FirstOrDefault(h =>
            string.Compare(h.Ad, ad.Trim(), TurkceKultur, System.Globalization.CompareOptions.IgnoreCase) == 0);
    }

    private static readonly System.Globalization.CultureInfo TurkceKultur = new("tr-TR");

    public async Task EkleAsync(EvcilHayvan hayvan, KullaniciKapsami kapsam)
    {
        // Sahip her zaman oturumdaki kullanıcıdır; formdan gelen değere güvenilmez.
        hayvan.SahipId = kapsam.KullaniciId;
        db.EvcilHayvanlar.Add(hayvan);
        await db.SaveChangesAsync();
    }

    public async Task<bool> GuncelleAsync(EvcilHayvan guncel, KullaniciKapsami kapsam)
    {
        var mevcut = await Erisilebilir(kapsam).FirstOrDefaultAsync(h => h.Id == guncel.Id);
        if (mevcut is null || (!kapsam.Yonetici && mevcut.SahipId != kapsam.KullaniciId))
        {
            return false;
        }

        mevcut.Ad = guncel.Ad;
        mevcut.Tur = guncel.Tur;
        mevcut.Irk = guncel.Irk;
        mevcut.DogumTarihi = guncel.DogumTarihi;
        mevcut.Kilo = guncel.Kilo;
        mevcut.FotografYolu = guncel.FotografYolu;
        await db.SaveChangesAsync();
        return true;
    }

    public async Task<EvcilHayvan?> SilAsync(int id, KullaniciKapsami kapsam)
    {
        var hayvan = await Erisilebilir(kapsam).FirstOrDefaultAsync(h => h.Id == id);
        if (hayvan is null || (!kapsam.Yonetici && hayvan.SahipId != kapsam.KullaniciId))
        {
            return null;
        }

        db.EvcilHayvanlar.Remove(hayvan); // aşı kayıtları ve randevular Cascade ile silinir
        await db.SaveChangesAsync();
        return hayvan;
    }

    // ---------- Aşı kayıtları ----------

    // Kullanıcının erişebildiği hayvanlara ait aşı kayıtları
    private IQueryable<AsiKaydi> ErisilebilirAsilar(KullaniciKapsami kapsam)
    {
        var hayvanlar = Erisilebilir(kapsam);
        return db.AsiKayitlari.Where(a => hayvanlar.Any(h => h.Id == a.EvcilHayvanId));
    }

    public Task<AsiKaydi?> AsiGetirAsync(int asiId, KullaniciKapsami kapsam) =>
        ErisilebilirAsilar(kapsam)
            .Include(a => a.EvcilHayvan)
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.Id == asiId);

    public async Task<bool> AsiEkleAsync(AsiKaydi asi, KullaniciKapsami kapsam)
    {
        if (!await Erisilebilir(kapsam).AnyAsync(h => h.Id == asi.EvcilHayvanId))
        {
            return false;
        }

        db.AsiKayitlari.Add(asi);
        await db.SaveChangesAsync();
        return true;
    }

    public async Task<bool> AsiGuncelleAsync(AsiKaydi guncel, KullaniciKapsami kapsam)
    {
        var mevcut = await ErisilebilirAsilar(kapsam)
            .FirstOrDefaultAsync(a => a.Id == guncel.Id);
        if (mevcut is null)
        {
            return false;
        }

        // Kaydın başka bir hayvana taşınması engellenir.
        mevcut.AsiAdi = guncel.AsiAdi;
        mevcut.YapilmaTarihi = guncel.YapilmaTarihi;
        mevcut.SonrakiDozTarihi = guncel.SonrakiDozTarihi;
        mevcut.Notlar = guncel.Notlar;
        await db.SaveChangesAsync();
        return true;
    }

    public async Task<AsiKaydi?> AsiSilAsync(int asiId, KullaniciKapsami kapsam)
    {
        var asi = await ErisilebilirAsilar(kapsam)
            .FirstOrDefaultAsync(a => a.Id == asiId);
        if (asi is null)
        {
            return null;
        }

        db.AsiKayitlari.Remove(asi);
        await db.SaveChangesAsync();
        return asi;
    }

    public async Task<AsiTakvimi?> AsiTakvimiAsync(int hayvanId, KullaniciKapsami kapsam)
    {
        var hayvan = await GetirAsync(hayvanId, kapsam);
        if (hayvan is null)
        {
            return null;
        }

        var gecmis = hayvan.AsiKayitlari
            .OrderByDescending(a => a.YapilmaTarihi)
            .ToList();

        // Her aşı türünün yalnızca en son yapılan dozuna bakılır; sonraki dozu olanlar takvime girer.
        var sonrakiDozlar = hayvan.AsiKayitlari
            .GroupBy(a => a.AsiAdi.Trim().ToLower())
            .Select(g => g.OrderByDescending(a => a.YapilmaTarihi).First())
            .Where(a => a.SonrakiDozTarihi.HasValue)
            .OrderBy(a => a.SonrakiDozTarihi)
            .Select(a => new AsiTakvimiSatiri(
                a,
                AsiDurumlari.Hesapla(a.SonrakiDozTarihi, Bugun),
                a.SonrakiDozTarihi!.Value.DayNumber - Bugun.DayNumber))
            .ToList();

        return new AsiTakvimi(hayvan, gecmis, sonrakiDozlar);
    }
}
