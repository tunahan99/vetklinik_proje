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
    public async Task<IActionResult> Create(int? hayvanId, int? hizmetId)
    {
        await FormListeleriniHazirlaAsync();
        return View(new RandevuFormViewModel
        {
            EvcilHayvanId = hayvanId,
            HizmetId = hizmetId,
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
    public async Task<IActionResult> Iptal(int id) =>
        SonucaGoreYonlendir(await randevuServisi.IptalEtAsync(id, User.Kapsam()), id, "Randevu iptal edildi.");

    // ---------- Onay mekanizması (Admin veya ilgili veteriner) ----------

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = $"{Roller.Admin},{Roller.Veteriner}")]
    public async Task<IActionResult> Onayla(int id, string? donusUrl) =>
        SonucaGoreYonlendir(await randevuServisi.OnaylaAsync(id, User.Kapsam()), id, "Randevu onaylandı.", donusUrl);

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = $"{Roller.Admin},{Roller.Veteriner}")]
    public async Task<IActionResult> Reddet(int id, string? redNedeni, string? donusUrl)
    {
        if (redNedeni?.Length > 500)
        {
            TempData["Hata"] = "Red nedeni en fazla 500 karakter olabilir.";
            return RedirectToAction(nameof(Details), new { id });
        }

        return SonucaGoreYonlendir(await randevuServisi.ReddetAsync(id, redNedeni, User.Kapsam()), id, "Randevu reddedildi.", donusUrl);
    }

    // Kalıcı silme (yalnızca Admin). Üye iptal eder, hekim reddeder; kayıt silinmez.
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roller.Admin)]
    public async Task<IActionResult> Sil(int id)
    {
        var sonuc = await randevuServisi.SilAsync(id, User.Kapsam());
        if (sonuc.Bulunamadi)
        {
            return NotFound();
        }

        TempData["Basari"] = "Randevu kaydı silindi.";
        return RedirectToAction(nameof(Index));
    }

    // Muayene notu girme / güncelleme (yalnızca randevunun hekimi)
    [Authorize(Roles = Roller.Veteriner)]
    public async Task<IActionResult> MuayeneNotu(int id)
    {
        var randevu = await randevuServisi.GetirAsync(id, User.Kapsam());
        if (randevu is null || !randevuServisi.MuayeneNotuGirebilirMi(randevu, User.Kapsam()))
        {
            return NotFound();
        }

        return View(randevu);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roller.Veteriner)]
    public async Task<IActionResult> MuayeneNotu(int id, string muayeneNotu)
    {
        var sonuc = await randevuServisi.MuayeneNotuKaydetAsync(id, muayeneNotu ?? string.Empty, User.Kapsam());
        if (sonuc.Bulunamadi)
        {
            return NotFound();
        }

        if (!sonuc.Basarili)
        {
            var randevu = await randevuServisi.GetirAsync(id, User.Kapsam());
            ModelState.AddModelError("muayeneNotu", sonuc.Hata!);
            ViewBag.GirilenNot = muayeneNotu;
            return View(randevu);
        }

        TempData["Basari"] = "Muayene notu kaydedildi, randevu tamamlandı.";
        return RedirectToAction(nameof(Details), new { id });
    }

    private IActionResult SonucaGoreYonlendir(IslemSonucu sonuc, int id, string basariMesaji, string? donusUrl = null)
    {
        if (sonuc.Bulunamadi)
        {
            return NotFound();
        }

        TempData[sonuc.Basarili ? "Basari" : "Hata"] = sonuc.Basarili ? basariMesaji : sonuc.Hata;

        // Panelden yapılan işlemlerde panele geri dön (yalnızca site içi adres kabul edilir)
        if (!string.IsNullOrEmpty(donusUrl) && Url.IsLocalUrl(donusUrl))
        {
            return LocalRedirect(donusUrl);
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
