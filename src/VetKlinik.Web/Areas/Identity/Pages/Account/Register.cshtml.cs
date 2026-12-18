using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using VetKlinik.Web.Models;

namespace VetKlinik.Web.Areas.Identity.Pages.Account;

[AllowAnonymous]
public class RegisterModel(
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager,
    ILogger<RegisterModel> logger) : PageModel
{
    [BindProperty]
    public InputModel Input { get; set; } = new();

    public string? ReturnUrl { get; set; }

    public class InputModel
    {
        [Required(ErrorMessage = "Ad zorunludur.")]
        [StringLength(50, ErrorMessage = "Ad en fazla {1} karakter olabilir.")]
        [Display(Name = "Ad")]
        public string Ad { get; set; } = string.Empty;

        [Required(ErrorMessage = "Soyad zorunludur.")]
        [StringLength(50, ErrorMessage = "Soyad en fazla {1} karakter olabilir.")]
        [Display(Name = "Soyad")]
        public string Soyad { get; set; } = string.Empty;

        [Required(ErrorMessage = "E-posta zorunludur.")]
        [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
        [Display(Name = "E-posta")]
        public string Email { get; set; } = string.Empty;

        [Phone(ErrorMessage = "Geçerli bir telefon numarası giriniz.")]
        [Display(Name = "Telefon")]
        public string? Telefon { get; set; }

        [Required(ErrorMessage = "Şifre zorunludur.")]
        [StringLength(100, MinimumLength = 3, ErrorMessage = "Şifre en az {2} karakter olmalıdır.")]
        [DataType(DataType.Password)]
        [Display(Name = "Şifre")]
        public string Password { get; set; } = string.Empty;

        [DataType(DataType.Password)]
        [Display(Name = "Şifre (Tekrar)")]
        [Compare(nameof(Password), ErrorMessage = "Şifreler eşleşmiyor.")]
        public string ConfirmPassword { get; set; } = string.Empty;
    }

    public void OnGet(string? returnUrl = null)
    {
        ReturnUrl = returnUrl;
    }

    public async Task<IActionResult> OnPostAsync(string? returnUrl = null)
    {
        returnUrl ??= Url.Content("~/");
        ReturnUrl = returnUrl;

        if (!ModelState.IsValid)
        {
            return Page();
        }

        var kullanici = new ApplicationUser
        {
            UserName = Input.Email,
            Email = Input.Email,
            Ad = Input.Ad.Trim(),
            Soyad = Input.Soyad.Trim(),
            PhoneNumber = Input.Telefon
        };

        var sonuc = await userManager.CreateAsync(kullanici, Input.Password);
        if (sonuc.Succeeded)
        {
            // Siteden kayıt olan herkes hayvan sahibi (Üye) rolündedir.
            await userManager.AddToRoleAsync(kullanici, Roller.Uye);
            logger.LogInformation("Yeni üye kaydı: {Email}", Input.Email);

            await signInManager.SignInAsync(kullanici, isPersistent: false);
            return LocalRedirect(returnUrl);
        }

        // Kullanıcı adı e-posta ile aynı olduğundan "kullanıcı adı alınmış" ve "e-posta alınmış"
        // hataları birlikte gelir; tek mesaj gösterilir. Diğer mesajlar TurkceIdentityHatalari'ndan gelir.
        var mesajlar = sonuc.Errors
            .Select(hata => hata.Code is "DuplicateUserName" or "DuplicateEmail"
                ? "Bu e-posta adresi ile kayıtlı bir hesap zaten var."
                : hata.Description)
            .Distinct();
        foreach (var mesaj in mesajlar)
        {
            ModelState.AddModelError(string.Empty, mesaj);
        }

        return Page();
    }
}
