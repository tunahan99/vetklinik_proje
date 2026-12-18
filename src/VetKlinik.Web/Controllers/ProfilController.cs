using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Web.Models;
using VetKlinik.Web.ViewModels;

namespace VetKlinik.Web.Controllers;

// Oturum açmış kullanıcının kendi bilgilerini ve şifresini güncellemesi.
// Kullanıcı her zaman oturumdaki kimlikten bulunur; adres çubuğundan başka bir hesaba erişilemez.
[Authorize(AuthenticationSchemes = "Identity.Application")]
public class ProfilController(UserManager<ApplicationUser> userManager, SignInManager<ApplicationUser> signInManager) : Controller
{
    public async Task<IActionResult> Index()
    {
        var kullanici = await userManager.GetUserAsync(User);
        if (kullanici is null)
        {
            return Challenge();
        }

        ViewBag.SifreFormu = new SifreDegistirViewModel();
        return View(await ModelOlusturAsync(kullanici));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index([Bind("Ad,Soyad,Telefon")] ProfilViewModel model)
    {
        var kullanici = await userManager.GetUserAsync(User);
        if (kullanici is null)
        {
            return Challenge();
        }

        if (!ModelState.IsValid)
        {
            var dolu = await ModelOlusturAsync(kullanici);
            model.Email = dolu.Email;
            model.Roller = dolu.Roller;
            ViewBag.SifreFormu = new SifreDegistirViewModel();
            return View(model);
        }

        kullanici.Ad = model.Ad.Trim();
        kullanici.Soyad = model.Soyad.Trim();
        kullanici.PhoneNumber = string.IsNullOrWhiteSpace(model.Telefon) ? null : model.Telefon.Trim();
        var sonuc = await userManager.UpdateAsync(kullanici);

        TempData[sonuc.Succeeded ? "Basari" : "Hata"] = sonuc.Succeeded
            ? "Profil bilgileriniz güncellendi."
            : string.Join(" ", sonuc.Errors.Select(e => e.Description));
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SifreDegistir(SifreDegistirViewModel form)
    {
        var kullanici = await userManager.GetUserAsync(User);
        if (kullanici is null)
        {
            return Challenge();
        }

        if (ModelState.IsValid)
        {
            var sonuc = await userManager.ChangePasswordAsync(kullanici, form.MevcutSifre, form.YeniSifre);
            if (sonuc.Succeeded)
            {
                // Güvenlik damgası değiştiği için oturum çerezi yenilenir
                await signInManager.RefreshSignInAsync(kullanici);
                TempData["Basari"] = "Şifreniz değiştirildi.";
                return RedirectToAction(nameof(Index));
            }

            foreach (var hata in sonuc.Errors)
            {
                ModelState.AddModelError(string.Empty, hata.Description);
            }
        }

        ViewBag.SifreFormu = form;
        ViewBag.SifreSekmesi = true;
        return View(nameof(Index), await ModelOlusturAsync(kullanici));
    }

    private async Task<ProfilViewModel> ModelOlusturAsync(ApplicationUser kullanici) => new()
    {
        Ad = kullanici.Ad,
        Soyad = kullanici.Soyad,
        Telefon = kullanici.PhoneNumber,
        Email = kullanici.Email ?? string.Empty,
        Roller = await userManager.GetRolesAsync(kullanici)
    };
}
