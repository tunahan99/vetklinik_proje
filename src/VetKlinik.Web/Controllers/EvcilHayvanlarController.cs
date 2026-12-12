using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Web.Models;
using VetKlinik.Web.Models.Enums;
using VetKlinik.Web.Services;
using VetKlinik.Web.ViewModels;

namespace VetKlinik.Web.Controllers;

// Üye kendi hayvanlarını, admin tüm hayvanları yönetir.
// Yetkisi olmayan kayıt istendiğinde 404 döner (kaydın varlığı bile belli edilmez).
[Authorize]
public class EvcilHayvanlarController(IEvcilHayvanServisi servis, IFotografServisi fotografServisi) : Controller
{
    public async Task<IActionResult> Index(string? arama, HayvanTuru? tur)
    {
        ViewBag.Arama = arama;
        ViewBag.Tur = tur;
        return View(await servis.ListeleAsync(User.Kapsam(), arama, tur));
    }

    public async Task<IActionResult> Details(int id)
    {
        var takvim = await servis.AsiTakvimiAsync(id, User.Kapsam());
        return takvim is null ? NotFound() : View(takvim);
    }

    [Authorize(Roles = Roller.Uye)]
    public IActionResult Create() => View(new EvcilHayvanFormViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roller.Uye)]
    public async Task<IActionResult> Create(EvcilHayvanFormViewModel model)
    {
        FotografiDogrula(model);
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var hayvan = new EvcilHayvan
        {
            Ad = model.Ad.Trim(),
            Tur = model.Tur!.Value,
            Irk = model.Irk?.Trim(),
            DogumTarihi = model.DogumTarihi!.Value,
            Kilo = model.Kilo!.Value
        };

        if (model.Fotograf is not null)
        {
            hayvan.FotografYolu = await fotografServisi.KaydetAsync(model.Fotograf);
        }

        await servis.EkleAsync(hayvan, User.Kapsam());
        TempData["Basari"] = $"{hayvan.Ad} kaydedildi. Aşı kayıtlarını ekleyebilirsiniz.";
        return RedirectToAction(nameof(Details), new { id = hayvan.Id });
    }

    public async Task<IActionResult> Edit(int id)
    {
        var hayvan = await servis.GetirAsync(id, User.Kapsam());
        if (hayvan is null || !DuzenleyebilirMi(hayvan))
        {
            return NotFound();
        }

        return View(new EvcilHayvanFormViewModel
        {
            Id = hayvan.Id,
            Ad = hayvan.Ad,
            Tur = hayvan.Tur,
            Irk = hayvan.Irk,
            DogumTarihi = hayvan.DogumTarihi,
            Kilo = hayvan.Kilo,
            MevcutFotografYolu = hayvan.FotografYolu
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, EvcilHayvanFormViewModel model)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        var mevcut = await servis.GetirAsync(id, User.Kapsam());
        if (mevcut is null || !DuzenleyebilirMi(mevcut))
        {
            return NotFound();
        }

        model.MevcutFotografYolu = mevcut.FotografYolu;
        FotografiDogrula(model);
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var eskiFotograf = mevcut.FotografYolu;
        var yeniFotograf = eskiFotograf;
        if (model.Fotograf is not null)
        {
            yeniFotograf = await fotografServisi.KaydetAsync(model.Fotograf);
        }
        else if (model.FotografiKaldir)
        {
            yeniFotograf = null;
        }

        var guncel = new EvcilHayvan
        {
            Id = id,
            Ad = model.Ad.Trim(),
            Tur = model.Tur!.Value,
            Irk = model.Irk?.Trim(),
            DogumTarihi = model.DogumTarihi!.Value,
            Kilo = model.Kilo!.Value,
            FotografYolu = yeniFotograf
        };

        if (!await servis.GuncelleAsync(guncel, User.Kapsam()))
        {
            return NotFound();
        }

        if (eskiFotograf != yeniFotograf)
        {
            fotografServisi.Sil(eskiFotograf);
        }

        TempData["Basari"] = $"{guncel.Ad} güncellendi.";
        return RedirectToAction(nameof(Details), new { id });
    }

    public async Task<IActionResult> Delete(int id)
    {
        var hayvan = await servis.GetirAsync(id, User.Kapsam());
        return hayvan is null || !DuzenleyebilirMi(hayvan) ? NotFound() : View(hayvan);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var silinen = await servis.SilAsync(id, User.Kapsam());
        if (silinen is null)
        {
            return NotFound();
        }

        fotografServisi.Sil(silinen.FotografYolu);
        TempData["Basari"] = $"{silinen.Ad} ve tüm kayıtları silindi.";
        return RedirectToAction(nameof(Index));
    }

    // Veteriner hastasını görüntüleyebilir ama düzenleyemez/silemez.
    private bool DuzenleyebilirMi(EvcilHayvan hayvan)
    {
        var kapsam = User.Kapsam();
        return kapsam.Yonetici || hayvan.SahipId == kapsam.KullaniciId;
    }

    private void FotografiDogrula(EvcilHayvanFormViewModel model)
    {
        if (model.Fotograf is not null && fotografServisi.Dogrula(model.Fotograf) is { } hata)
        {
            ModelState.AddModelError(nameof(model.Fotograf), hata);
        }
    }
}
