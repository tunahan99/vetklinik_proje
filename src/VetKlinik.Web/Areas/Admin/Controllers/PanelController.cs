using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Data;
using VetKlinik.Web.Models;
using VetKlinik.Web.Models.Enums;

namespace VetKlinik.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = Roller.Admin)]
public class PanelController(ApplicationDbContext db) : Controller
{
    public async Task<IActionResult> Index()
    {
        ViewBag.KlinikSayisi = await db.Klinikler.CountAsync();
        ViewBag.HizmetSayisi = await db.Hizmetler.CountAsync();
        ViewBag.VeterinerSayisi = await db.Veterinerler.CountAsync();
        ViewBag.EvcilHayvanSayisi = await db.EvcilHayvanlar.CountAsync();
        ViewBag.BekleyenRandevuSayisi = await db.Randevular.CountAsync(r => r.Durum == RandevuDurumu.Bekliyor);
        return View();
    }
}
