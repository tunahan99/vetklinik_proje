using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Data;
using VetKlinik.Web.Models;
using VetKlinik.Web.Models.Enums;
using VetKlinik.Web.Services;
using VetKlinik.Web.ViewModels;

namespace VetKlinik.Web.Controllers;

[Authorize]
public class RandevularController(
    IRandevuServisi randevuServisi,
    IEvcilHayvanServisi hayvanServisi,
    ApplicationDbContext db) : Controller
{
    public async Task<IActionResult> Index(RandevuDurumu? durum)
    {
        ViewBag.Durum = durum;
        return View(await randevuServisi.ListeleAsync(User.Kapsam(), durum));
    }

    public async Task<IActionResult> Details(int id)
    {
        var randevu = await randevuServisi.GetirAsync(id, User.Kapsam());
        return randevu is null ? NotFound() : View(randevu);
    }

    [Authorize(Roles = Roller.Uye)]
    public async Task<IActionResult> Create(int? hayvanId)
    {
        await FormListeleriniHazirlaAsync();
        return View(new RandevuFormViewModel
        {
            EvcilHayvanId = hayvanId,
            Tarih = DateOnly.FromDateTime(DateTime.Today.AddDays(1))
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roller.Uye)]
    public async Task<IActionResult> Create(RandevuFormViewModel model)
    {
        if (ModelState.IsValid)
        {
            // Tüm iş kuralları (müsaitlik, çakışma, hizmet süresi) servis katmanında kontrol edilir.
            var sonuc = await randevuServisi.OlusturAsync(new RandevuTalebi(
                model.EvcilHayvanId!.Value,
                model.HizmetId!.Value,
                model.VeterinerId!.Value,
                model.Tarih!.Value.ToDateTime(model.Saat!.Value),
                model.SahipNotu), User.Kapsam());

            if (sonuc.Basarili)
            {
                TempData["Basari"] = "Randevu talebiniz alındı. Veteriner hekim onayladığında durumu \"Onaylandı\" olarak güncellenecektir.";
                return RedirectToAction(nameof(Details), new { id = sonuc.Randevu!.Id });
            }

            ModelState.AddModelError(string.Empty, sonuc.Hata!);
            ViewBag.Alternatifler = sonuc.AlternatifSaatler;
        }

        await FormListeleriniHazirlaAsync();
        return View(model);
    }

    // jQuery ile çağrılır: seçilen hizmet ve tarih için hekimlerin boş saatleri
    [HttpGet]
    public async Task<IActionResult> UygunSaatler(int hizmetId, DateOnly tarih)
    {
        var hekimler = await randevuServisi.UygunSaatlerAsync(hizmetId, tarih);
        return Json(hekimler.Select(h => new
        {
            h.VeterinerId,
            h.AdSoyad,
            h.Uzmanliklar,
            Saatler = h.Saatler.Select(s => s.ToString("HH:mm"))
        }));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Iptal(int id)
    {
        var (basarili, hata) = await randevuServisi.IptalEtAsync(id, User.Kapsam());
        if (!basarili && hata is null)
        {
            return NotFound();
        }

        if (basarili)
        {
            TempData["Basari"] = "Randevu iptal edildi.";
        }
        else
        {
            TempData["Hata"] = hata;
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    private async Task FormListeleriniHazirlaAsync()
    {
        ViewBag.Hayvanlar = await hayvanServisi.ListeleAsync(User.Kapsam());

        // Yalnızca en az bir hekimin verdiği hizmetler listelenir
        ViewBag.Hizmetler = await db.Hizmetler
            .Where(h => h.Veterinerler.Any())
            .OrderBy(h => h.Ad)
            .AsNoTracking()
            .ToListAsync();
    }
}
