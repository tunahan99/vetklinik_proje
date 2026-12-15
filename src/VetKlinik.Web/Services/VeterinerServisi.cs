using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Data;
using VetKlinik.Web.Models;

namespace VetKlinik.Web.Services;

public interface IVeterinerServisi
{
    Task<List<Veteriner>> ListeleAsync(int? uzmanlikId = null, int? hizmetId = null, string? arama = null);
    Task<Veteriner?> GetirAsync(int id);
}

// Hekim listeleme / filtreleme sorguları (REST API ve MCP ortak kullanır)
public class VeterinerServisi(ApplicationDbContext db) : IVeterinerServisi
{
    public async Task<List<Veteriner>> ListeleAsync(int? uzmanlikId = null, int? hizmetId = null, string? arama = null)
    {
        var sorgu = db.Veterinerler
            .Include(v => v.Klinik)
            .Include(v => v.Uzmanliklar)
            .Include(v => v.Hizmetler)
            .AsNoTracking();

        if (uzmanlikId.HasValue)
        {
            sorgu = sorgu.Where(v => v.Uzmanliklar.Any(u => u.Id == uzmanlikId));
        }

        if (hizmetId.HasValue)
        {
            sorgu = sorgu.Where(v => v.Hizmetler.Any(h => h.Id == hizmetId));
        }

        if (!string.IsNullOrWhiteSpace(arama))
        {
            var aranan = arama.Trim().ToLower();
            sorgu = sorgu.Where(v => (v.Ad + " " + v.Soyad).ToLower().Contains(aranan));
        }

        return await sorgu.OrderBy(v => v.Ad).ThenBy(v => v.Soyad).ToListAsync();
    }

    public Task<Veteriner?> GetirAsync(int id) =>
        db.Veterinerler
            .Include(v => v.Klinik)
            .Include(v => v.Uzmanliklar)
            .Include(v => v.Hizmetler).ThenInclude(h => h.Klinik)
            .Include(v => v.Musaitlikler)
            .AsNoTracking()
            .FirstOrDefaultAsync(v => v.Id == id);
}
