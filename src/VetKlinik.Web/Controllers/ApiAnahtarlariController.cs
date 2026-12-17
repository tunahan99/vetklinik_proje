using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Web.Services;

namespace VetKlinik.Web.Controllers;

// Kullanıcının MCP istemcileri ve REST API için kişisel anahtarlarını yönetmesi.
// Yalnızca tarayıcı oturumuyla (çerez) erişilir; bir API anahtarıyla yeni anahtar üretilemez.
[Authorize(AuthenticationSchemes = "Identity.Application")]
public class ApiAnahtarlariController(IApiAnahtariServisi servis) : Controller
{
    public async Task<IActionResult> Index()
    {
        ViewBag.McpAdresi = $"{Request.Scheme}://{Request.Host}/mcp";
        return View(await servis.ListeleAsync(User.Kapsam().KullaniciId));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Olustur([Required(ErrorMessage = "Anahtar adı zorunludur.")]
                                             [StringLength(50, ErrorMessage = "Anahtar adı en fazla 50 karakter olabilir.")] string? ad)
    {
        var kullaniciId = User.Kapsam().KullaniciId;
        if (!ModelState.IsValid || string.IsNullOrWhiteSpace(ad))
        {
            TempData["Hata"] = ModelState.Values.SelectMany(v => v.Errors).FirstOrDefault()?.ErrorMessage ?? "Anahtar adı zorunludur.";
            return RedirectToAction(nameof(Index));
        }

        var mevcut = await servis.ListeleAsync(kullaniciId);
        if (mevcut.Count >= ApiAnahtariServisi.KullaniciBasinaEnFazla)
        {
            TempData["Hata"] = $"En fazla {ApiAnahtariServisi.KullaniciBasinaEnFazla} anahtar oluşturabilirsiniz. Kullanmadığınız bir anahtarı silin.";
            return RedirectToAction(nameof(Index));
        }

        var (_, duzAnahtar) = await servis.OlusturAsync(kullaniciId, ad);

        // Anahtar yalnızca bir kez gösterilir
        TempData["YeniAnahtar"] = duzAnahtar;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Sil(int id)
    {
        if (!await servis.SilAsync(id, User.Kapsam().KullaniciId))
        {
            return NotFound();
        }

        TempData["Basari"] = "Anahtar silindi; bu anahtarı kullanan istemciler artık erişemez.";
        return RedirectToAction(nameof(Index));
    }
}
