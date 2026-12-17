using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Data;
using VetKlinik.Web.Models;

namespace VetKlinik.Web.Services;

public interface IApiAnahtariServisi
{
    Task<(ApiAnahtari Kayit, string DuzAnahtar)> OlusturAsync(string kullaniciId, string ad);
    Task<List<ApiAnahtari>> ListeleAsync(string kullaniciId);
    Task<bool> SilAsync(int id, string kullaniciId);
    Task<ApiAnahtari?> DogrulaAsync(string duzAnahtar);
}

public class ApiAnahtariServisi(ApplicationDbContext db) : IApiAnahtariServisi
{
    private const string AnahtarOneki = "vk_";
    public const int KullaniciBasinaEnFazla = 10;

    public async Task<(ApiAnahtari Kayit, string DuzAnahtar)> OlusturAsync(string kullaniciId, string ad)
    {
        // 32 bayt kriptografik rastgele değer -> URL uyumlu Base64
        var rastgele = RandomNumberGenerator.GetBytes(32);
        var duzAnahtar = AnahtarOneki + Convert.ToBase64String(rastgele).TrimEnd('=').Replace('+', '-').Replace('/', '_');

        var kayit = new ApiAnahtari
        {
            KullaniciId = kullaniciId,
            Ad = ad.Trim(),
            Onek = duzAnahtar[..9],
            AnahtarOzeti = Ozetle(duzAnahtar),
            OlusturmaTarihi = DateTime.Now
        };

        db.ApiAnahtarlari.Add(kayit);
        await db.SaveChangesAsync();

        // Düz anahtar yalnızca bu an kullanıcıya gösterilir, veritabanına yazılmaz.
        return (kayit, duzAnahtar);
    }

    public Task<List<ApiAnahtari>> ListeleAsync(string kullaniciId) =>
        db.ApiAnahtarlari
            .Where(a => a.KullaniciId == kullaniciId)
            .OrderByDescending(a => a.OlusturmaTarihi)
            .AsNoTracking()
            .ToListAsync();

    public async Task<bool> SilAsync(int id, string kullaniciId)
    {
        var kayit = await db.ApiAnahtarlari.FirstOrDefaultAsync(a => a.Id == id && a.KullaniciId == kullaniciId);
        if (kayit is null)
        {
            return false;
        }

        db.ApiAnahtarlari.Remove(kayit);
        await db.SaveChangesAsync();
        return true;
    }

    public async Task<ApiAnahtari?> DogrulaAsync(string duzAnahtar)
    {
        if (string.IsNullOrWhiteSpace(duzAnahtar) || !duzAnahtar.StartsWith(AnahtarOneki))
        {
            return null;
        }

        var ozet = Ozetle(duzAnahtar);
        var kayit = await db.ApiAnahtarlari.FirstOrDefaultAsync(a => a.AnahtarOzeti == ozet);
        if (kayit is null)
        {
            return null;
        }

        // Son kullanım zamanı dakikada bir güncellenir (her istekte yazma yapmamak için)
        if (kayit.SonKullanimTarihi is null || kayit.SonKullanimTarihi < DateTime.Now.AddMinutes(-1))
        {
            kayit.SonKullanimTarihi = DateTime.Now;
            await db.SaveChangesAsync();
        }

        return kayit;
    }

    private static string Ozetle(string duzAnahtar) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(duzAnahtar)));
}
