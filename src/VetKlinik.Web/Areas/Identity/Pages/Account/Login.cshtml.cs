using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using VetKlinik.Web.Models;

namespace VetKlinik.Web.Areas.Identity.Pages.Account;

[AllowAnonymous]
public class LoginModel(
    SignInManager<ApplicationUser> signInManager,
    UserManager<ApplicationUser> userManager,
    ILogger<LoginModel> logger) : PageModel
{
    [BindProperty]
    public InputModel Input { get; set; } = new();

    public string? ReturnUrl { get; set; }

    public class InputModel
    {
        [Required(ErrorMessage = "E-posta zorunludur.")]
        [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
        [Display(Name = "E-posta")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Şifre zorunludur.")]
        [DataType(DataType.Password)]
        [Display(Name = "Şifre")]
        public string Password { get; set; } = string.Empty;

        [Display(Name = "Beni hatırla")]
        public bool RememberMe { get; set; }
    }

    public async Task OnGetAsync(string? returnUrl = null)
    {
        // Önceki harici oturum çerezlerini temizle
        await HttpContext.SignOutAsync(IdentityConstants.ExternalScheme);
        ReturnUrl = returnUrl ?? Url.Content("~/");
    }

    public async Task<IActionResult> OnPostAsync(string? returnUrl = null)
    {
        returnUrl ??= Url.Content("~/");
        ReturnUrl = returnUrl;

        if (!ModelState.IsValid)
        {
            return Page();
        }

        var sonuc = await signInManager.PasswordSignInAsync(
            Input.Email, Input.Password, Input.RememberMe, lockoutOnFailure: true);

        if (sonuc.Succeeded)
        {
            logger.LogInformation("Giriş yapıldı: {Email}", Input.Email);

            // Admin ve veteriner kendi paneline, üye istenen sayfaya yönlendirilir.
            if (returnUrl == Url.Content("~/"))
            {
                var kullanici = await userManager.FindByEmailAsync(Input.Email);
                if (kullanici is not null && await userManager.IsInRoleAsync(kullanici, Roller.Admin))
                {
                    return RedirectToAction("Index", "Panel", new { area = "Admin" });
                }

                if (kullanici is not null && await userManager.IsInRoleAsync(kullanici, Roller.Veteriner))
                {
                    return RedirectToAction("Index", "Panel", new { area = "Veteriner" });
                }
            }

            return LocalRedirect(returnUrl);
        }

        if (sonuc.IsLockedOut)
        {
            ModelState.AddModelError(string.Empty, "Çok fazla hatalı deneme yapıldı. Hesabınız kısa süreliğine kilitlendi.");
            return Page();
        }

        ModelState.AddModelError(string.Empty, "E-posta veya şifre hatalı.");
        return Page();
    }
}
