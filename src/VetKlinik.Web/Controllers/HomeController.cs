using System.Diagnostics;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Data;
using VetKlinik.Web.Models;
using VetKlinik.Web.Models.Enums;
using VetKlinik.Web.Services;
using VetKlinik.Web.ViewModels;

namespace VetKlinik.Web.Controllers;

public class HomeController(ApplicationDbContext db, IVeterinerServisi veterinerServisi) : Controller
{
    public async Task<IActionResult> Index()
    {
        var model = new AnaSayfaViewModel
        {
            Klinik = await db.Klinikler.AsNoTracking().OrderBy(k => k.Id).FirstOrDefaultAsync(),
            Hizmetler = await db.Hizmetler.AsNoTracking().OrderBy(h => h.Ucret).ToListAsync(),
            Veterinerler = await veterinerServisi.ListeleAsync()
        };

        if (User.IsInRole(Roller.Uye))
        {
            await UyeOzetiniDoldurAsync(model, User.Kapsam().KullaniciId);
        }

        return View(model);
    }

    // Üyenin ana sayfada gördüğü özet: sıradaki randevu ve 30 gün içindeki / geciken aşılar.
    // Sorgular yalnızca oturumdaki kullanıcının hayvanlarıyla sınırlıdır.
    private async Task UyeOzetiniDoldurAsync(AnaSayfaViewModel model, string kullaniciId)
    {
        var simdi = DateTime.Now;
        model.SiradakiRandevu = await db.Randevular
            .AsNoTracking()
            .Include(r => r.EvcilHayvan)
            .Include(r => r.Hizmet)
            .Include(r => r.Veteriner)
            .Where(r => r.EvcilHayvan!.SahipId == kullaniciId
                        && r.BaslangicZamani > simdi
                        && (r.Durum == RandevuDurumu.Bekliyor || r.Durum == RandevuDurumu.Onaylandi))
            .OrderBy(r => r.BaslangicZamani)
            .FirstOrDefaultAsync();

        var kayitlar = await db.AsiKayitlari
            .AsNoTracking()
            .Where(a => a.EvcilHayvan!.SahipId == kullaniciId)
            .Select(a => new { a.EvcilHayvanId, HayvanAdi = a.EvcilHayvan!.Ad, a.AsiAdi, a.YapilmaTarihi, a.SonrakiDozTarihi })
            .ToListAsync();

        // Her hayvanın her aşısı için yalnızca en son doz dikkate alınır
        var bugun = DateOnly.FromDateTime(simdi);
        model.YaklasanAsilar = kayitlar
            .GroupBy(a => (a.EvcilHayvanId, Ad: a.AsiAdi.Trim().ToLower()))
            .Select(g => g.OrderByDescending(a => a.YapilmaTarihi).First())
            .Where(a => a.SonrakiDozTarihi.HasValue)
            .Select(a => new YaklasanAsi(a.EvcilHayvanId, a.HayvanAdi, a.AsiAdi, a.SonrakiDozTarihi!.Value,
                AsiDurumlari.Hesapla(a.SonrakiDozTarihi, bugun)))
            .Where(a => a.Durum is AsiDurumu.Gecikti or AsiDurumu.Yaklasiyor)
            .OrderBy(a => a.Tarih)
            .Take(5)
            .ToList();
    }

    public IActionResult Privacy()
    {
        return View();
    }

    // 404, 403 gibi durum kodları için Türkçe sayfa (UseStatusCodePagesWithReExecute)
    [Route("Home/Durum/{kod:int}")]
    public IActionResult Durum(int kod)
    {
        // REST API ve MCP isteklerinde HTML sayfa yerine yalnızca durum kodu döner
        var yol = HttpContext.Features.Get<IStatusCodeReExecuteFeature>()?.OriginalPath ?? "";
        if (yol.StartsWith("/api", StringComparison.OrdinalIgnoreCase) || yol.StartsWith("/mcp", StringComparison.OrdinalIgnoreCase))
        {
            return StatusCode(kod);
        }

        Response.StatusCode = kod;
        ViewBag.Kod = kod;
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
