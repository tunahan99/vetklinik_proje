using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Data;
using VetKlinik.Web.Models;
using VetKlinik.Web.Models.Enums;

namespace VetKlinik.Web.Services;

// Seçilen gün ve hizmet için bir hekimin boş başlangıç saatleri
public sealed record UygunHekim(
    int VeterinerId,
    string AdSoyad,
    IReadOnlyList<string> Uzmanliklar,
    IReadOnlyList<TimeOnly> Saatler);

public sealed record RandevuTalebi(
    int EvcilHayvanId,
    int HizmetId,
    int VeterinerId,
    DateTime Baslangic,
    string? SahipNotu);

// Randevu oluşturma sonucu: başarısızsa nedeni ve (varsa) aynı gün için alternatif saatler döner.
public sealed record RandevuSonucu(
    bool Basarili,
    Randevu? Randevu,
    string? Hata,
    IReadOnlyList<TimeOnly> AlternatifSaatler)
{
    public static RandevuSonucu Basari(Randevu r) => new(true, r, null, []);
    public static RandevuSonucu Basarisiz(string hata, IReadOnlyList<TimeOnly>? alternatifler = null) =>
        new(false, null, hata, alternatifler ?? []);
}

// Onay / red / iptal / tamamlama gibi durum değişikliklerinin sonucu.
// Bulunamadi: kayıt yok veya kullanıcının erişimi yok (controller 404 döner).
public sealed record IslemSonucu(bool Basarili, bool Bulunamadi, string? Hata)
{
    public static readonly IslemSonucu Tamam = new(true, false, null);
    public static readonly IslemSonucu Yok = new(false, true, null);
    public static IslemSonucu Basarisiz(string hata) => new(false, false, hata);
}

public interface IRandevuServisi
{
    Task<List<UygunHekim>> UygunSaatlerAsync(int hizmetId, DateOnly tarih, int? veterinerId = null);
    Task<RandevuSonucu> OlusturAsync(RandevuTalebi talep, KullaniciKapsami kapsam);
    Task<List<Randevu>> ListeleAsync(KullaniciKapsami kapsam, RandevuDurumu? durum = null);
    Task<Randevu?> GetirAsync(int id, KullaniciKapsami kapsam);
    Task<IslemSonucu> IptalEtAsync(int id, KullaniciKapsami kapsam);
    Task<IslemSonucu> OnaylaAsync(int id, KullaniciKapsami kapsam);
    Task<IslemSonucu> ReddetAsync(int id, string? neden, KullaniciKapsami kapsam);
    Task<IslemSonucu> MuayeneNotuKaydetAsync(int id, string muayeneNotu, KullaniciKapsami kapsam);
    Task<IslemSonucu> SilAsync(int id, KullaniciKapsami kapsam);
    bool OnaylayabilirMi(Randevu randevu, KullaniciKapsami kapsam);
    bool MuayeneNotuGirebilirMi(Randevu randevu, KullaniciKapsami kapsam);
}

public class RandevuServisi(ApplicationDbContext db) : IRandevuServisi
{
    // Saat seçenekleri 15 dakikalık aralıklarla üretilir.
    public const int SaatAraligiDakika = 15;

    // Çakışma hesabına dahil edilen durumlar (reddedilen / iptal edilen randevular saati boşaltır)
    private static readonly RandevuDurumu[] AktifDurumlar =
        [RandevuDurumu.Bekliyor, RandevuDurumu.Onaylandi, RandevuDurumu.Tamamlandi];

    // Aynı anda gelen iki talebin aynı saati kapmasını önlemek için kontrol + kayıt tek seferde yapılır.
    private static readonly SemaphoreSlim OlusturmaKilidi = new(1, 1);

    public async Task<List<UygunHekim>> UygunSaatlerAsync(int hizmetId, DateOnly tarih, int? veterinerId = null)
    {
        var hizmet = await db.Hizmetler.AsNoTracking().FirstOrDefaultAsync(h => h.Id == hizmetId);
        if (hizmet is null)
        {
            return [];
        }

        // Hizmeti verebilen ve o gün müsaitliği olan hekimler
        var hekimler = await db.Veterinerler
            .Include(v => v.Klinik)
            .Include(v => v.Uzmanliklar)
            .Include(v => v.Musaitlikler.Where(m => m.Gun == tarih.DayOfWeek))
            .Where(v => v.Hizmetler.Any(h => h.Id == hizmetId))
            .Where(v => veterinerId == null || v.Id == veterinerId)
            .OrderBy(v => v.Ad).ThenBy(v => v.Soyad)
            .AsNoTracking()
            .ToListAsync();

        var hekimIdleri = hekimler.Select(v => v.Id).ToList();
        var gunBaslangic = tarih.ToDateTime(TimeOnly.MinValue);
        var gunBitis = gunBaslangic.AddDays(1);

        // O günün dolu randevuları tek sorguda alınır
        var doluRandevular = await db.Randevular
            .Where(r => hekimIdleri.Contains(r.VeterinerId)
                        && AktifDurumlar.Contains(r.Durum)
                        && r.BaslangicZamani < gunBitis
                        && r.BitisZamani > gunBaslangic)
            .Select(r => new { r.VeterinerId, r.BaslangicZamani, r.BitisZamani })
            .ToListAsync();

        var simdi = DateTime.Now;
        return hekimler.Select(v =>
        {
            var dolu = doluRandevular.Where(r => r.VeterinerId == v.Id)
                .Select(r => (r.BaslangicZamani, r.BitisZamani))
                .ToList();

            var saatler = BosSaatleriHesapla(v, hizmet.SureDakika, tarih, dolu, simdi);
            return new UygunHekim(v.Id, v.AdSoyad, v.Uzmanliklar.Select(u => u.Ad).OrderBy(a => a).ToList(), saatler);
        }).ToList();
    }

    private static List<TimeOnly> BosSaatleriHesapla(
        Veteriner hekim, int sureDakika, DateOnly tarih,
        List<(DateTime Baslangic, DateTime Bitis)> dolu, DateTime simdi)
    {
        var sonuc = new List<TimeOnly>();
        foreach (var m in hekim.Musaitlikler.Where(m => m.Gun == tarih.DayOfWeek).OrderBy(m => m.BaslangicSaati))
        {
            // Müsaitlik aralığını kliniğin çalışma saatleriyle sınırla
            var aralikBaslangic = m.BaslangicSaati > hekim.Klinik!.AcilisSaati ? m.BaslangicSaati : hekim.Klinik.AcilisSaati;
            var aralikBitis = m.BitisSaati < hekim.Klinik.KapanisSaati ? m.BitisSaati : hekim.Klinik.KapanisSaati;

            // Dakika cinsinden çalışılır (TimeOnly gece yarısında başa sardığı için)
            var ilkDakika = (int)aralikBaslangic.ToTimeSpan().TotalMinutes;
            var sonDakika = (int)aralikBitis.ToTimeSpan().TotalMinutes;
            for (var dakika = ilkDakika; dakika + sureDakika <= sonDakika; dakika += SaatAraligiDakika)
            {
                var saat = TimeOnly.FromTimeSpan(TimeSpan.FromMinutes(dakika));
                var baslangic = tarih.ToDateTime(saat);
                var bitis = baslangic.AddMinutes(sureDakika);
                if (baslangic <= simdi)
                {
                    continue; // geçmiş saatler
                }

                var cakisiyor = dolu.Any(d => d.Baslangic < bitis && baslangic < d.Bitis);
                if (!cakisiyor)
                {
                    sonuc.Add(saat);
                }
            }
        }

        return sonuc;
    }

    public async Task<RandevuSonucu> OlusturAsync(RandevuTalebi talep, KullaniciKapsami kapsam)
    {
        await OlusturmaKilidi.WaitAsync();
        try
        {
            // 1) Evcil hayvan bu kullanıcıya ait mi?
            var hayvan = await db.EvcilHayvanlar.AsNoTracking()
                .FirstOrDefaultAsync(h => h.Id == talep.EvcilHayvanId && h.SahipId == kapsam.KullaniciId);
            if (hayvan is null)
            {
                return RandevuSonucu.Basarisiz("Evcil hayvan bulunamadı.");
            }

            // 2) Hizmet ve hekim geçerli mi, hekim bu hizmeti veriyor mu?
            var hizmet = await db.Hizmetler.AsNoTracking().FirstOrDefaultAsync(h => h.Id == talep.HizmetId);
            if (hizmet is null)
            {
                return RandevuSonucu.Basarisiz("Hizmet bulunamadı.");
            }

            var hekim = await db.Veterinerler
                .Include(v => v.Klinik)
                .Include(v => v.Hizmetler)
                .Include(v => v.Musaitlikler)
                .AsNoTracking()
                .FirstOrDefaultAsync(v => v.Id == talep.VeterinerId);
            if (hekim is null)
            {
                return RandevuSonucu.Basarisiz("Veteriner hekim bulunamadı.");
            }

            if (hekim.Hizmetler.All(h => h.Id != hizmet.Id))
            {
                return RandevuSonucu.Basarisiz($"{hekim.AdSoyad} \"{hizmet.Ad}\" hizmetini vermemektedir.");
            }

            var baslangic = talep.Baslangic;
            var bitis = baslangic.AddMinutes(hizmet.SureDakika);
            var tarih = DateOnly.FromDateTime(baslangic);
            var saat = TimeOnly.FromDateTime(baslangic);
            var bitisSaati = TimeOnly.FromDateTime(bitis);

            // Hata durumunda aynı gün için alternatif saatleri öner
            async Task<RandevuSonucu> Reddet(string neden)
            {
                var uygun = await UygunSaatlerAsync(hizmet.Id, tarih, hekim.Id);
                return RandevuSonucu.Basarisiz(neden, uygun.FirstOrDefault()?.Saatler);
            }

            // 3) Geçmiş bir zaman olamaz
            if (baslangic <= DateTime.Now)
            {
                return RandevuSonucu.Basarisiz("Geçmiş bir tarih veya saat için randevu alınamaz.");
            }

            // 4) Gün sonunu aşmamalı ve kliniğin çalışma saatleri içinde olmalı
            if (bitis.Date != baslangic.Date || saat < hekim.Klinik!.AcilisSaati || bitisSaati > hekim.Klinik.KapanisSaati)
            {
                return await Reddet(
                    $"Klinik {hekim.Klinik!.AcilisSaati:HH\\:mm} - {hekim.Klinik.KapanisSaati:HH\\:mm} saatleri arasında hizmet vermektedir. " +
                    $"\"{hizmet.Ad}\" {hizmet.SureDakika} dakika sürdüğü için {saat:HH\\:mm} başlangıcı uygun değil.");
            }

            // 5) Hekimin o günkü müsaitlik aralığına, hizmet süresiyle birlikte sığmalı
            var gununMusaitlikleri = hekim.Musaitlikler.Where(m => m.Gun == tarih.DayOfWeek).ToList();
            if (gununMusaitlikleri.Count == 0)
            {
                return RandevuSonucu.Basarisiz($"{hekim.AdSoyad} {Helpers.GunAdlari.Turkce(tarih.DayOfWeek)} günleri çalışmamaktadır.");
            }

            if (!gununMusaitlikleri.Any(m => m.BaslangicSaati <= saat && bitisSaati <= m.BitisSaati))
            {
                var araliklar = string.Join(", ", gununMusaitlikleri.OrderBy(m => m.BaslangicSaati)
                    .Select(m => $"{m.BaslangicSaati:HH\\:mm}-{m.BitisSaati:HH\\:mm}"));
                return await Reddet(
                    $"{hekim.AdSoyad} bu gün yalnızca {araliklar} saatleri arasında müsaittir. " +
                    $"{saat:HH\\:mm}-{bitisSaati:HH\\:mm} aralığı ({hizmet.SureDakika} dk) bu saatlere sığmıyor.");
            }

            // 6) Hekimin başka bir randevusuyla çakışmamalı (hizmet süresi dahil)
            var cakisan = await db.Randevular
                .Include(r => r.Hizmet)
                .AsNoTracking()
                .Where(r => r.VeterinerId == hekim.Id
                            && AktifDurumlar.Contains(r.Durum)
                            && r.BaslangicZamani < bitis
                            && baslangic < r.BitisZamani)
                .OrderBy(r => r.BaslangicZamani)
                .FirstOrDefaultAsync();
            if (cakisan is not null)
            {
                return await Reddet(
                    $"{hekim.AdSoyad} {cakisan.BaslangicZamani:HH\\:mm}-{cakisan.BitisZamani:HH\\:mm} saatleri arasında başka bir randevuda. " +
                    $"Seçtiğiniz {saat:HH\\:mm}-{bitisSaati:HH\\:mm} aralığı bu randevuyla çakışıyor.");
            }

            // 7) Aynı hayvanın aynı saatte başka bir randevusu olmamalı
            var hayvanMesgul = await db.Randevular.AnyAsync(r =>
                r.EvcilHayvanId == hayvan.Id
                && AktifDurumlar.Contains(r.Durum)
                && r.BaslangicZamani < bitis
                && baslangic < r.BitisZamani);
            if (hayvanMesgul)
            {
                return await Reddet($"{hayvan.Ad} için bu saatlerde zaten başka bir randevu var.");
            }

            var randevu = new Randevu
            {
                EvcilHayvanId = hayvan.Id,
                VeterinerId = hekim.Id,
                HizmetId = hizmet.Id,
                BaslangicZamani = baslangic,
                BitisZamani = bitis,
                SureDakika = hizmet.SureDakika,
                Ucret = hizmet.Ucret,
                Durum = RandevuDurumu.Bekliyor,
                SahipNotu = string.IsNullOrWhiteSpace(talep.SahipNotu) ? null : talep.SahipNotu.Trim(),
                OlusturmaTarihi = DateTime.Now
            };

            db.Randevular.Add(randevu);
            await db.SaveChangesAsync();
            return RandevuSonucu.Basari(randevu);
        }
        finally
        {
            OlusturmaKilidi.Release();
        }
    }

    // Üye kendi hayvanlarının, veteriner kendisine alınmış, admin tüm randevuları görür.
    private IQueryable<Randevu> Erisilebilir(KullaniciKapsami kapsam)
    {
        var sorgu = db.Randevular.AsQueryable();
        if (kapsam.Yonetici)
        {
            return sorgu;
        }

        return sorgu.Where(r => r.EvcilHayvan!.SahipId == kapsam.KullaniciId
                                || (kapsam.Veteriner && r.Veteriner!.KullaniciId == kapsam.KullaniciId));
    }

    public async Task<List<Randevu>> ListeleAsync(KullaniciKapsami kapsam, RandevuDurumu? durum = null)
    {
        var sorgu = Erisilebilir(kapsam)
            .Include(r => r.EvcilHayvan).ThenInclude(h => h!.Sahip)
            .Include(r => r.Veteriner)
            .Include(r => r.Hizmet)
            .AsNoTracking();

        if (durum.HasValue)
        {
            sorgu = sorgu.Where(r => r.Durum == durum);
        }

        return await sorgu.OrderByDescending(r => r.BaslangicZamani).ToListAsync();
    }

    public Task<Randevu?> GetirAsync(int id, KullaniciKapsami kapsam) =>
        Erisilebilir(kapsam)
            .Include(r => r.EvcilHayvan).ThenInclude(h => h!.Sahip)
            .Include(r => r.Veteriner).ThenInclude(v => v!.Klinik)
            .Include(r => r.Hizmet)
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.Id == id);

    public async Task<IslemSonucu> IptalEtAsync(int id, KullaniciKapsami kapsam)
    {
        // Yalnızca hayvan sahibi (veya admin) iptal edebilir
        var randevu = await db.Randevular
            .Include(r => r.EvcilHayvan)
            .FirstOrDefaultAsync(r => r.Id == id
                                      && (kapsam.Yonetici || r.EvcilHayvan!.SahipId == kapsam.KullaniciId));
        if (randevu is null)
        {
            return IslemSonucu.Yok;
        }

        if (randevu.Durum is not (RandevuDurumu.Bekliyor or RandevuDurumu.Onaylandi))
        {
            return IslemSonucu.Basarisiz("Yalnızca bekleyen veya onaylanmış randevular iptal edilebilir.");
        }

        if (randevu.BaslangicZamani <= DateTime.Now)
        {
            return IslemSonucu.Basarisiz("Başlamış veya geçmiş bir randevu iptal edilemez.");
        }

        return await DurumDegistirAsync(randevu, RandevuDurumu.IptalEdildi);
    }

    // ---------- Onay mekanizması ----------

    // Onay / red: admin veya randevunun kendi hekimi
    public bool OnaylayabilirMi(Randevu randevu, KullaniciKapsami kapsam) =>
        kapsam.Yonetici || KendiHekimiMi(randevu, kapsam);

    // Muayene notu: yalnızca randevunun kendi hekimi
    public bool MuayeneNotuGirebilirMi(Randevu randevu, KullaniciKapsami kapsam) =>
        KendiHekimiMi(randevu, kapsam);

    private static bool KendiHekimiMi(Randevu randevu, KullaniciKapsami kapsam) =>
        kapsam.Veteriner && randevu.Veteriner?.KullaniciId == kapsam.KullaniciId;

    // İşlem yapılacak randevuyu getirir; kullanıcının görme yetkisi yoksa null döner.
    private Task<Randevu?> IslemIcinGetirAsync(int id, KullaniciKapsami kapsam) =>
        Erisilebilir(kapsam)
            .Include(r => r.Veteriner)
            .FirstOrDefaultAsync(r => r.Id == id);

    public async Task<IslemSonucu> OnaylaAsync(int id, KullaniciKapsami kapsam)
    {
        var randevu = await IslemIcinGetirAsync(id, kapsam);
        if (randevu is null)
        {
            return IslemSonucu.Yok;
        }

        if (!OnaylayabilirMi(randevu, kapsam))
        {
            return IslemSonucu.Basarisiz("Bu randevuyu yalnızca ilgili veteriner hekim veya yönetici onaylayabilir.");
        }

        if (randevu.Durum != RandevuDurumu.Bekliyor)
        {
            return IslemSonucu.Basarisiz("Yalnızca \"Bekliyor\" durumundaki randevular onaylanabilir.");
        }

        if (randevu.BaslangicZamani <= DateTime.Now)
        {
            return IslemSonucu.Basarisiz("Saati geçmiş bir randevu onaylanamaz.");
        }

        return await DurumDegistirAsync(randevu, RandevuDurumu.Onaylandi);
    }

    public async Task<IslemSonucu> ReddetAsync(int id, string? neden, KullaniciKapsami kapsam)
    {
        var randevu = await IslemIcinGetirAsync(id, kapsam);
        if (randevu is null)
        {
            return IslemSonucu.Yok;
        }

        if (!OnaylayabilirMi(randevu, kapsam))
        {
            return IslemSonucu.Basarisiz("Bu randevuyu yalnızca ilgili veteriner hekim veya yönetici reddedebilir.");
        }

        if (randevu.Durum != RandevuDurumu.Bekliyor)
        {
            return IslemSonucu.Basarisiz("Yalnızca \"Bekliyor\" durumundaki randevular reddedilebilir.");
        }

        // Reddedilen randevu çakışma hesabından çıkar; saat tekrar boşa çıkar.
        randevu.RedNedeni = string.IsNullOrWhiteSpace(neden) ? null : neden.Trim();
        return await DurumDegistirAsync(randevu, RandevuDurumu.Reddedildi);
    }

    public async Task<IslemSonucu> MuayeneNotuKaydetAsync(int id, string muayeneNotu, KullaniciKapsami kapsam)
    {
        var randevu = await IslemIcinGetirAsync(id, kapsam);
        if (randevu is null)
        {
            return IslemSonucu.Yok;
        }

        if (!MuayeneNotuGirebilirMi(randevu, kapsam))
        {
            return IslemSonucu.Basarisiz("Muayene notunu yalnızca randevunun veteriner hekimi girebilir.");
        }

        if (string.IsNullOrWhiteSpace(muayeneNotu) || muayeneNotu.Trim().Length < 5)
        {
            return IslemSonucu.Basarisiz("Muayene notu en az 5 karakter olmalıdır.");
        }

        switch (randevu.Durum)
        {
            case RandevuDurumu.Onaylandi when randevu.BaslangicZamani > DateTime.Now:
                return IslemSonucu.Basarisiz("Randevu saati gelmeden muayene notu girilemez.");

            case RandevuDurumu.Onaylandi:
                // İlk not girildiğinde randevu tamamlanır
                randevu.MuayeneNotu = muayeneNotu.Trim();
                return await DurumDegistirAsync(randevu, RandevuDurumu.Tamamlandi);

            case RandevuDurumu.Tamamlandi:
                // Tamamlanmış randevunun notu güncellenebilir
                randevu.MuayeneNotu = muayeneNotu.Trim();
                randevu.DurumGuncellemeTarihi = DateTime.Now;
                await db.SaveChangesAsync();
                return IslemSonucu.Tamam;

            default:
                return IslemSonucu.Basarisiz("Muayene notu yalnızca onaylanmış veya tamamlanmış randevulara girilebilir.");
        }
    }

    // Kalıcı silme yalnızca yöneticiye açıktır; üye ve hekim için iptal / red kullanılır.
    public async Task<IslemSonucu> SilAsync(int id, KullaniciKapsami kapsam)
    {
        if (!kapsam.Yonetici)
        {
            return IslemSonucu.Yok;
        }

        var randevu = await db.Randevular.FindAsync(id);
        if (randevu is null)
        {
            return IslemSonucu.Yok;
        }

        db.Randevular.Remove(randevu);
        await db.SaveChangesAsync();
        return IslemSonucu.Tamam;
    }

    private async Task<IslemSonucu> DurumDegistirAsync(Randevu randevu, RandevuDurumu yeniDurum)
    {
        randevu.Durum = yeniDurum;
        randevu.DurumGuncellemeTarihi = DateTime.Now;
        await db.SaveChangesAsync();
        return IslemSonucu.Tamam;
    }
}
