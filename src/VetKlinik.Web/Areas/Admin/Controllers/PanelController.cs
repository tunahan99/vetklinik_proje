using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Data;
using VetKlinik.Web.Models;
using VetKlinik.Web.Models.Enums;
using VetKlinik.Web.Services;

namespace VetKlinik.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = Roller.Admin)]
public class PanelController(ApplicationDbContext db, IRaporServisi raporServisi) : Controller
{
    public async Task<IActionResult> Index(DateOnly? baslangic, DateOnly? bitis)
    {
        // Hizmet raporu: varsayılan aralık içinde bulunulan ay
        var bugun = DateOnly.FromDateTime(DateTime.Today);
        var ilk = baslangic ?? new DateOnly(bugun.Year, bugun.Month, 1);
        var son = bitis ?? ilk.AddMonths(1).AddDays(-1);
        if (son < ilk)
        {
            TempData["Hata"] = "Bitiş tarihi başlangıç tarihinden önce olamaz.";
            (ilk, son) = (son, ilk);
        }
        ViewBag.Rapor = await raporServisi.HizmetRaporuAsync(ilk, son);

        ViewBag.KlinikSayisi = await db.Klinikler.CountAsync();
        ViewBag.HizmetSayisi = await db.Hizmetler.CountAsync();
        ViewBag.VeterinerSayisi = await db.Veterinerler.CountAsync();
        ViewBag.EvcilHayvanSayisi = await db.EvcilHayvanlar.CountAsync();
        ViewBag.BekleyenRandevuSayisi = await db.Randevular.CountAsync(r => r.Durum == RandevuDurumu.Bekliyor);
        return View();
    }
}
