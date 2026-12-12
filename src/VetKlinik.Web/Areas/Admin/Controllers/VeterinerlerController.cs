using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Data;
using VetKlinik.Web.Helpers;
using VetKlinik.Web.Models;
using VetKlinik.Web.ViewModels;

namespace VetKlinik.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = Roller.Admin)]
public class VeterinerlerController(ApplicationDbContext db, UserManager<ApplicationUser> userManager) : Controller
{
    public async Task<IActionResult> Index(int? uzmanlikId)
    {
        var sorgu = db.Veterinerler
            .Include(v => v.Klinik)
            .Include(v => v.Uzmanliklar)
            .Include(v => v.Hizmetler)
            .Include(v => v.Kullanici)
            .AsNoTracking();

        // LINQ ile uzmanlık alanına göre filtreleme
        if (uzmanlikId.HasValue)
        {
            sorgu = sorgu.Where(v => v.Uzmanliklar.Any(u => u.Id == uzmanlikId));
        }

        ViewBag.UzmanlikId = new SelectList(await db.Uzmanliklar.OrderBy(u => u.Ad).ToListAsync(), "Id", "Ad", uzmanlikId);
        return View(await sorgu.OrderBy(v => v.Ad).ThenBy(v => v.Soyad).ToListAsync());
    }

    public async Task<IActionResult> Details(int id)
    {
        var veteriner = await db.Veterinerler
            .Include(v => v.Klinik)
            .Include(v => v.Uzmanliklar)
            .Include(v => v.Hizmetler)
            .Include(v => v.Musaitlikler)
            .Include(v => v.Kullanici)
            .AsNoTracking()
            .FirstOrDefaultAsync(v => v.Id == id);

        if (veteriner is null)
        {
            return NotFound();
        }

        ViewBag.YeniMusaitlik = new VeterinerMusaitlik
        {
            VeterinerId = id,
            Gun = DayOfWeek.Monday,
            BaslangicSaati = veteriner.Klinik!.AcilisSaati,
            BitisSaati = veteriner.Klinik.KapanisSaati
        };
        return View(veteriner);
    }

    public async Task<IActionResult> Create()
    {
        await FormListeleriniHazirlaAsync();
        return View(new VeterinerFormViewModel { KlinikId = 1 });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(VeterinerFormViewModel model)
    {
        await HesapBilgileriniDogrulaAsync(model, mevcutKullaniciId: null);
        await HizmetlerKlinikteMiAsync(model);

        if (!ModelState.IsValid)
        {
            await FormListeleriniHazirlaAsync();
            return View(model);
        }

        var veteriner = new Veteriner
        {
            Ad = model.Ad.Trim(),
            Soyad = model.Soyad.Trim(),
            Telefon = model.Telefon,
            KlinikId = model.KlinikId!.Value,
            Uzmanliklar = await db.Uzmanliklar.Where(u => model.SeciliUzmanlikIdleri.Contains(u.Id)).ToListAsync(),
            Hizmetler = await db.Hizmetler.Where(h => model.SeciliHizmetIdleri.Contains(h.Id)).ToListAsync()
        };

        if (!string.IsNullOrWhiteSpace(model.Email))
        {
            var (kullanici, hata) = await HesapOlusturAsync(model);
            if (kullanici is null)
            {
                ModelState.AddModelError(string.Empty, hata!);
                await FormListeleriniHazirlaAsync();
                return View(model);
            }
            veteriner.KullaniciId = kullanici.Id;
        }

        db.Veterinerler.Add(veteriner);
        await db.SaveChangesAsync();

        TempData["Basari"] = $"{veteriner.AdSoyad} eklendi. Şimdi müsaitlik saatlerini tanımlayabilirsiniz.";
        return RedirectToAction(nameof(Details), new { id = veteriner.Id });
    }

    public async Task<IActionResult> Edit(int id)
    {
        var veteriner = await db.Veterinerler
            .Include(v => v.Uzmanliklar)
            .Include(v => v.Hizmetler)
            .Include(v => v.Kullanici)
            .AsNoTracking()
            .FirstOrDefaultAsync(v => v.Id == id);

        if (veteriner is null)
        {
            return NotFound();
        }

        var model = new VeterinerFormViewModel
        {
            Id = veteriner.Id,
            Ad = veteriner.Ad,
            Soyad = veteriner.Soyad,
            Telefon = veteriner.Telefon,
            KlinikId = veteriner.KlinikId,
            SeciliUzmanlikIdleri = veteriner.Uzmanliklar.Select(u => u.Id).ToList(),
            SeciliHizmetIdleri = veteriner.Hizmetler.Select(h => h.Id).ToList(),
            Email = veteriner.Kullanici?.Email,
            HesabiVar = veteriner.KullaniciId is not null
        };

        await FormListeleriniHazirlaAsync();
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, VeterinerFormViewModel model)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        var veteriner = await db.Veterinerler
            .Include(v => v.Uzmanliklar)
            .Include(v => v.Hizmetler)
            .Include(v => v.Kullanici)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (veteriner is null)
        {
            return NotFound();
        }

        model.HesabiVar = veteriner.KullaniciId is not null;
        await HesapBilgileriniDogrulaAsync(model, veteriner.KullaniciId);
        await HizmetlerKlinikteMiAsync(model);

        if (!ModelState.IsValid)
        {
            await FormListeleriniHazirlaAsync();
            return View(model);
        }

        veteriner.Ad = model.Ad.Trim();
        veteriner.Soyad = model.Soyad.Trim();
        veteriner.Telefon = model.Telefon;
        veteriner.KlinikId = model.KlinikId!.Value;

        // Çoka-çok ilişkileri güncelle: listeyi temizleyip seçilenleri ekle
        veteriner.Uzmanliklar.Clear();
        foreach (var uzmanlik in await db.Uzmanliklar.Where(u => model.SeciliUzmanlikIdleri.Contains(u.Id)).ToListAsync())
        {
            veteriner.Uzmanliklar.Add(uzmanlik);
        }

        veteriner.Hizmetler.Clear();
        foreach (var hizmet in await db.Hizmetler.Where(h => model.SeciliHizmetIdleri.Contains(h.Id)).ToListAsync())
        {
            veteriner.Hizmetler.Add(hizmet);
        }

        if (veteriner.Kullanici is not null)
        {
            // Mevcut hesabın adı güncellenir; şifre alanı doluysa şifre sıfırlanır.
            veteriner.Kullanici.Ad = veteriner.Ad;
            veteriner.Kullanici.Soyad = veteriner.Soyad;
            if (!string.IsNullOrWhiteSpace(model.Sifre))
            {
                var token = await userManager.GeneratePasswordResetTokenAsync(veteriner.Kullanici);
                var sonuc = await userManager.ResetPasswordAsync(veteriner.Kullanici, token, model.Sifre);
                if (!sonuc.Succeeded)
                {
                    ModelState.AddModelError(nameof(model.Sifre), string.Join(" ", sonuc.Errors.Select(e => e.Description)));
                    await FormListeleriniHazirlaAsync();
                    return View(model);
                }
            }
        }
        else if (!string.IsNullOrWhiteSpace(model.Email))
        {
            var (kullanici, hata) = await HesapOlusturAsync(model);
            if (kullanici is null)
            {
                ModelState.AddModelError(string.Empty, hata!);
                await FormListeleriniHazirlaAsync();
                return View(model);
            }
            veteriner.KullaniciId = kullanici.Id;
        }

        await db.SaveChangesAsync();
        TempData["Basari"] = $"{veteriner.AdSoyad} güncellendi.";
        return RedirectToAction(nameof(Details), new { id });
    }

    public async Task<IActionResult> Delete(int id)
    {
        var veteriner = await db.Veterinerler
            .Include(v => v.Klinik)
            .Include(v => v.Kullanici)
            .AsNoTracking()
            .FirstOrDefaultAsync(v => v.Id == id);

        if (veteriner is null)
        {
            return NotFound();
        }

        ViewBag.RandevuSayisi = await db.Randevular.CountAsync(r => r.VeterinerId == id);
        return View(veteriner);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var veteriner = await db.Veterinerler.FindAsync(id);
        if (veteriner is null)
        {
            return NotFound();
        }

        if (await db.Randevular.AnyAsync(r => r.VeterinerId == id))
        {
            TempData["Hata"] = "Bu hekime ait randevular olduğu için silinemez.";
            return RedirectToAction(nameof(Index));
        }

        var kullaniciId = veteriner.KullaniciId;
        db.Veterinerler.Remove(veteriner); // müsaitlikler Cascade ile silinir
        await db.SaveChangesAsync();

        // Hekimin giriş hesabı da kaldırılır
        if (kullaniciId is not null && await userManager.FindByIdAsync(kullaniciId) is { } kullanici)
        {
            await userManager.DeleteAsync(kullanici);
        }

        TempData["Basari"] = $"{veteriner.AdSoyad} silindi.";
        return RedirectToAction(nameof(Index));
    }

    // ---------- Müsaitlik saatleri ----------

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MusaitlikEkle([Bind("VeterinerId,Gun,BaslangicSaati,BitisSaati")] VeterinerMusaitlik musaitlik)
    {
        var veteriner = await db.Veterinerler
            .Include(v => v.Klinik)
            .FirstOrDefaultAsync(v => v.Id == musaitlik.VeterinerId);

        if (veteriner is null)
        {
            return NotFound();
        }

        string? hata = null;
        if (!ModelState.IsValid)
        {
            hata = string.Join(" ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage));
        }
        else if (musaitlik.BaslangicSaati < veteriner.Klinik!.AcilisSaati || musaitlik.BitisSaati > veteriner.Klinik.KapanisSaati)
        {
            hata = $"Müsaitlik, klinik çalışma saatleri ({veteriner.Klinik.AcilisSaati:HH\\:mm} - {veteriner.Klinik.KapanisSaati:HH\\:mm}) içinde olmalıdır.";
        }
        else if (await db.VeterinerMusaitlikleri.AnyAsync(m =>
                     m.VeterinerId == musaitlik.VeterinerId &&
                     m.Gun == musaitlik.Gun &&
                     m.BaslangicSaati < musaitlik.BitisSaati &&
                     musaitlik.BaslangicSaati < m.BitisSaati))
        {
            hata = $"{GunAdlari.Turkce(musaitlik.Gun)} günü için bu saatlerle çakışan bir müsaitlik zaten var.";
        }

        if (hata is not null)
        {
            TempData["Hata"] = hata;
        }
        else
        {
            db.VeterinerMusaitlikleri.Add(musaitlik);
            await db.SaveChangesAsync();
            TempData["Basari"] = $"{GunAdlari.Turkce(musaitlik.Gun)} {musaitlik.BaslangicSaati:HH\\:mm} - {musaitlik.BitisSaati:HH\\:mm} müsaitliği eklendi.";
        }

        return RedirectToAction(nameof(Details), new { id = musaitlik.VeterinerId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MusaitlikSil(int id)
    {
        var musaitlik = await db.VeterinerMusaitlikleri.FindAsync(id);
        if (musaitlik is null)
        {
            return NotFound();
        }

        db.VeterinerMusaitlikleri.Remove(musaitlik);
        await db.SaveChangesAsync();
        TempData["Basari"] = "Müsaitlik kaldırıldı.";
        return RedirectToAction(nameof(Details), new { id = musaitlik.VeterinerId });
    }

    // ---------- Yardımcı metotlar ----------

    private async Task FormListeleriniHazirlaAsync()
    {
        ViewBag.Klinikler = new SelectList(await db.Klinikler.OrderBy(k => k.Ad).ToListAsync(), "Id", "Ad");
        ViewBag.Uzmanliklar = await db.Uzmanliklar.OrderBy(u => u.Ad).AsNoTracking().ToListAsync();
        ViewBag.Hizmetler = await db.Hizmetler.Include(h => h.Klinik).OrderBy(h => h.Ad).AsNoTracking().ToListAsync();
    }

    private async Task HizmetlerKlinikteMiAsync(VeterinerFormViewModel model)
    {
        if (model.KlinikId is null)
        {
            return;
        }

        // Hekim yalnızca çalıştığı kliniğin hizmetlerini verebilir.
        var gecersizVar = await db.Hizmetler
            .AnyAsync(h => model.SeciliHizmetIdleri.Contains(h.Id) && h.KlinikId != model.KlinikId);
        if (gecersizVar)
        {
            ModelState.AddModelError(nameof(model.SeciliHizmetIdleri), "Seçilen hizmetlerin tamamı hekimin çalıştığı kliniğe ait olmalıdır.");
        }
    }

    private async Task HesapBilgileriniDogrulaAsync(VeterinerFormViewModel model, string? mevcutKullaniciId)
    {
        if (mevcutKullaniciId is not null)
        {
            return; // Mevcut hesabın e-postası bu ekrandan değiştirilmez.
        }

        if (!string.IsNullOrWhiteSpace(model.Email))
        {
            if (string.IsNullOrWhiteSpace(model.Sifre))
            {
                ModelState.AddModelError(nameof(model.Sifre), "Hesap oluşturmak için şifre giriniz.");
            }

            if (await userManager.FindByEmailAsync(model.Email) is not null)
            {
                ModelState.AddModelError(nameof(model.Email), "Bu e-posta ile kayıtlı bir kullanıcı zaten var.");
            }
        }
    }

    private async Task<(ApplicationUser? Kullanici, string? Hata)> HesapOlusturAsync(VeterinerFormViewModel model)
    {
        var kullanici = new ApplicationUser
        {
            UserName = model.Email,
            Email = model.Email,
            EmailConfirmed = true,
            Ad = model.Ad.Trim(),
            Soyad = model.Soyad.Trim(),
            PhoneNumber = model.Telefon
        };

        var sonuc = await userManager.CreateAsync(kullanici, model.Sifre!);
        if (!sonuc.Succeeded)
        {
            return (null, string.Join(" ", sonuc.Errors.Select(e => e.Description)));
        }

        await userManager.AddToRoleAsync(kullanici, Roller.Veteriner);
        return (kullanici, null);
    }
}
