using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Data;
using VetKlinik.Web.Dtos;
using VetKlinik.Web.Models.Enums;

namespace VetKlinik.Web.Services;

public interface IRaporServisi
{
    Task<HizmetRaporuDto> HizmetRaporuAsync(DateOnly baslangic, DateOnly bitis);
}

public class RaporServisi(ApplicationDbContext db) : IRaporServisi
{
    // Hizmet türüne göre randevu sayısı ve ciro raporu.
    // Gruplama ve toplama LINQ ile veritabanında (SQL GROUP BY / SUM) yapılır.
    public async Task<HizmetRaporuDto> HizmetRaporuAsync(DateOnly baslangic, DateOnly bitis)
    {
        var ilk = baslangic.ToDateTime(TimeOnly.MinValue);
        var son = bitis.AddDays(1).ToDateTime(TimeOnly.MinValue);

        var satirlar = await db.Randevular
            .Where(r => r.BaslangicZamani >= ilk && r.BaslangicZamani < son)
            .GroupBy(r => new { r.HizmetId, r.Hizmet!.Ad })
            .Select(g => new HizmetRaporSatiriDto(
                g.Key.HizmetId,
                g.Key.Ad,
                g.Count(),
                g.Count(r => r.Durum == RandevuDurumu.Bekliyor),
                g.Count(r => r.Durum == RandevuDurumu.Onaylandi),
                g.Count(r => r.Durum == RandevuDurumu.Tamamlandi),
                g.Count(r => r.Durum == RandevuDurumu.Reddedildi || r.Durum == RandevuDurumu.IptalEdildi),
                // Gerçekleşen ciro: tamamlanan randevular
                g.Where(r => r.Durum == RandevuDurumu.Tamamlandi).Sum(r => r.Ucret),
                // Beklenen ciro: henüz gerçekleşmemiş, onaylanmış veya onay bekleyen randevular
                g.Where(r => r.Durum == RandevuDurumu.Onaylandi || r.Durum == RandevuDurumu.Bekliyor).Sum(r => r.Ucret)))
            .ToListAsync();

        // Sıralama bellekte yapılır (küçük, gruplanmış sonuç kümesi)
        satirlar = satirlar
            .OrderByDescending(s => s.GerceklesenCiro)
            .ThenByDescending(s => s.ToplamRandevu)
            .ToList();

        return new HizmetRaporuDto(
            baslangic,
            bitis,
            satirlar.Sum(s => s.ToplamRandevu),
            satirlar.Sum(s => s.GerceklesenCiro),
            satirlar.Sum(s => s.BeklenenCiro),
            satirlar);
    }
}
