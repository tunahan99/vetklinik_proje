using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Data;
using VetKlinik.Web.Models;

namespace VetKlinik.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = Roller.Admin)]
public class HizmetlerController(ApplicationDbContext db) : Controller
{
    public async Task<IActionResult> Index(int? klinikId)
    {
        var sorgu = db.Hizmetler
            .Include(h => h.Klinik)
            .Include(h => h.Veterinerler)
            .AsNoTracking();

        if (klinikId.HasValue)
        {
            sorgu = sorgu.Where(h => h.KlinikId == klinikId);
        }

        ViewBag.KlinikId = new SelectList(await db.Klinikler.OrderBy(k => k.Ad).ToListAsync(), "Id", "Ad", klinikId);
        return View(await sorgu.OrderBy(h => h.Klinik!.Ad).ThenBy(h => h.Ad).ToListAsync());
    }

    public async Task<IActionResult> Create()
    {
        await KlinikListesiHazirlaAsync();
        return View(new Hizmet { SureDakika = 30 });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Ad,Aciklama,SureDakika,Ucret,KlinikId")] Hizmet hizmet)
    {
        if (!await db.Klinikler.AnyAsync(k => k.Id == hizmet.KlinikId))
        {
            ModelState.AddModelError(nameof(Hizmet.KlinikId), "Geçerli bir klinik seçiniz.");
        }

        if (!ModelState.IsValid)
        {
            await KlinikListesiHazirlaAsync(hizmet.KlinikId);
            return View(hizmet);
        }

        db.Hizmetler.Add(hizmet);
        await db.SaveChangesAsync();
        TempData["Basari"] = $"\"{hizmet.Ad}\" hizmeti eklendi.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var hizmet = await db.Hizmetler.FindAsync(id);
        if (hizmet is null)
        {
            return NotFound();
        }

        await KlinikListesiHazirlaAsync(hizmet.KlinikId);
        return View(hizmet);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,Ad,Aciklama,SureDakika,Ucret,KlinikId")] Hizmet hizmet)
    {
        if (id != hizmet.Id)
        {
            return BadRequest();
        }

        if (!await db.Klinikler.AnyAsync(k => k.Id == hizmet.KlinikId))
        {
            ModelState.AddModelError(nameof(Hizmet.KlinikId), "Geçerli bir klinik seçiniz.");
        }

        if (!ModelState.IsValid)
        {
            await KlinikListesiHazirlaAsync(hizmet.KlinikId);
            return View(hizmet);
        }

        if (!await db.Hizmetler.AnyAsync(h => h.Id == id))
        {
            return NotFound();
        }

        // Not: Fiyat değişikliği eski randevuları etkilemez, randevuda ücret ayrıca saklanır.
        db.Update(hizmet);
        await db.SaveChangesAsync();
        TempData["Basari"] = $"\"{hizmet.Ad}\" hizmeti güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Delete(int id)
    {
        var hizmet = await db.Hizmetler
            .Include(h => h.Klinik)
            .AsNoTracking()
            .FirstOrDefaultAsync(h => h.Id == id);
        if (hizmet is null)
        {
            return NotFound();
        }

        ViewBag.RandevuSayisi = await db.Randevular.CountAsync(r => r.HizmetId == id);
        return View(hizmet);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var hizmet = await db.Hizmetler.FindAsync(id);
        if (hizmet is null)
        {
            return NotFound();
        }

        if (await db.Randevular.AnyAsync(r => r.HizmetId == id))
        {
            TempData["Hata"] = "Bu hizmete ait randevular olduğu için silinemez.";
            return RedirectToAction(nameof(Index));
        }

        db.Hizmetler.Remove(hizmet);
        await db.SaveChangesAsync();
        TempData["Basari"] = $"\"{hizmet.Ad}\" hizmeti silindi.";
        return RedirectToAction(nameof(Index));
    }

    private async Task KlinikListesiHazirlaAsync(int? seciliId = null)
    {
        ViewBag.KlinikId = new SelectList(await db.Klinikler.OrderBy(k => k.Ad).ToListAsync(), "Id", "Ad", seciliId);
    }
}
