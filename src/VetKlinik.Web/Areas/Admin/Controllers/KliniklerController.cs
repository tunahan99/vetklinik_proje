using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Data;
using VetKlinik.Web.Models;

namespace VetKlinik.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = Roller.Admin)]
public class KliniklerController(ApplicationDbContext db) : Controller
{
    public async Task<IActionResult> Index()
    {
        var klinikler = await db.Klinikler
            .Include(k => k.Hizmetler)
            .Include(k => k.Veterinerler)
            .OrderBy(k => k.Ad)
            .AsNoTracking()
            .ToListAsync();
        return View(klinikler);
    }

    public IActionResult Create() => View(new Klinik());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Ad,Adres,Telefon,AcilisSaati,KapanisSaati")] Klinik klinik)
    {
        if (!ModelState.IsValid)
        {
            return View(klinik);
        }

        db.Klinikler.Add(klinik);
        await db.SaveChangesAsync();
        TempData["Basari"] = $"\"{klinik.Ad}\" kliniği eklendi.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var klinik = await db.Klinikler.FindAsync(id);
        return klinik is null ? NotFound() : View(klinik);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,Ad,Adres,Telefon,AcilisSaati,KapanisSaati")] Klinik klinik)
    {
        if (id != klinik.Id)
        {
            return BadRequest();
        }

        if (!ModelState.IsValid)
        {
            return View(klinik);
        }

        if (!await db.Klinikler.AnyAsync(k => k.Id == id))
        {
            return NotFound();
        }

        db.Update(klinik);
        await db.SaveChangesAsync();
        TempData["Basari"] = $"\"{klinik.Ad}\" kliniği güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Delete(int id)
    {
        var klinik = await db.Klinikler
            .Include(k => k.Hizmetler)
            .Include(k => k.Veterinerler)
            .AsNoTracking()
            .FirstOrDefaultAsync(k => k.Id == id);
        return klinik is null ? NotFound() : View(klinik);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var klinik = await db.Klinikler.FindAsync(id);
        if (klinik is null)
        {
            return NotFound();
        }

        // Hizmeti veya hekimi olan klinik silinemez (Restrict ilişkisi)
        var bagliKayitVar = await db.Hizmetler.AnyAsync(h => h.KlinikId == id)
                            || await db.Veterinerler.AnyAsync(v => v.KlinikId == id);
        if (bagliKayitVar)
        {
            TempData["Hata"] = "Bu kliniğe bağlı hizmet veya veteriner hekim olduğu için silinemez.";
            return RedirectToAction(nameof(Index));
        }

        db.Klinikler.Remove(klinik);
        await db.SaveChangesAsync();
        TempData["Basari"] = $"\"{klinik.Ad}\" kliniği silindi.";
        return RedirectToAction(nameof(Index));
    }
}
