using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Web.Models;
using VetKlinik.Web.Services;

namespace VetKlinik.Web.Controllers;

// Aşı kayıtları her zaman bir evcil hayvanın detay sayfası üzerinden yönetilir.
// Erişim kontrolü servis katmanında hayvanın sahibine göre yapılır.
[Authorize]
public class AsiKayitlariController(IEvcilHayvanServisi servis) : Controller
{
    public async Task<IActionResult> Create(int hayvanId)
    {
        var hayvan = await servis.GetirAsync(hayvanId, User.Kapsam());
        if (hayvan is null)
        {
            return NotFound();
        }

        ViewBag.HayvanAdi = hayvan.Ad;
        return View(new AsiKaydi
        {
            EvcilHayvanId = hayvanId,
            YapilmaTarihi = DateOnly.FromDateTime(DateTime.Today)
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("EvcilHayvanId,AsiAdi,YapilmaTarihi,SonrakiDozTarihi,Notlar")] AsiKaydi asi)
    {
        var hayvan = await servis.GetirAsync(asi.EvcilHayvanId, User.Kapsam());
        if (hayvan is null)
        {
            return NotFound();
        }

        if (!ModelState.IsValid)
        {
            ViewBag.HayvanAdi = hayvan.Ad;
            return View(asi);
        }

        asi.AsiAdi = asi.AsiAdi.Trim();
        await servis.AsiEkleAsync(asi, User.Kapsam());
        TempData["Basari"] = $"{asi.AsiAdi} aşısı {hayvan.Ad} için kaydedildi.";
        return RedirectToAction("Details", "EvcilHayvanlar", new { id = asi.EvcilHayvanId });
    }

    public async Task<IActionResult> Edit(int id)
    {
        var asi = await servis.AsiGetirAsync(id, User.Kapsam());
        if (asi is null)
        {
            return NotFound();
        }

        ViewBag.HayvanAdi = asi.EvcilHayvan!.Ad;
        return View(asi);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,EvcilHayvanId,AsiAdi,YapilmaTarihi,SonrakiDozTarihi,Notlar")] AsiKaydi asi)
    {
        if (id != asi.Id)
        {
            return BadRequest();
        }

        var mevcut = await servis.AsiGetirAsync(id, User.Kapsam());
        if (mevcut is null)
        {
            return NotFound();
        }

        if (!ModelState.IsValid)
        {
            ViewBag.HayvanAdi = mevcut.EvcilHayvan!.Ad;
            return View(asi);
        }

        asi.AsiAdi = asi.AsiAdi.Trim();
        await servis.AsiGuncelleAsync(asi, User.Kapsam());
        TempData["Basari"] = $"{asi.AsiAdi} aşı kaydı güncellendi.";
        return RedirectToAction("Details", "EvcilHayvanlar", new { id = mevcut.EvcilHayvanId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var silinen = await servis.AsiSilAsync(id, User.Kapsam());
        if (silinen is null)
        {
            return NotFound();
        }

        TempData["Basari"] = $"{silinen.AsiAdi} aşı kaydı silindi.";
        return RedirectToAction("Details", "EvcilHayvanlar", new { id = silinen.EvcilHayvanId });
    }
}
