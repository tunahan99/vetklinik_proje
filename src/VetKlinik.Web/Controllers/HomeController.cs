using System.Diagnostics;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Data;
using VetKlinik.Web.Models;
using VetKlinik.Web.Services;
using VetKlinik.Web.ViewModels;

namespace VetKlinik.Web.Controllers;

public class HomeController(ApplicationDbContext db, IVeterinerServisi veterinerServisi) : Controller
{
    public async Task<IActionResult> Index()
    {
        var model = new AnaSayfaViewModel
        {
            Klinik = await db.Klinikler.AsNoTracking().OrderBy(k => k.Id).FirstOrDefaultAsync(),
            Hizmetler = await db.Hizmetler.AsNoTracking().OrderBy(h => h.Ucret).ToListAsync(),
            Veterinerler = await veterinerServisi.ListeleAsync()
        };
        return View(model);
    }

    public IActionResult Privacy()
    {
        return View();
    }

    // 404, 403 gibi durum kodları için Türkçe sayfa (UseStatusCodePagesWithReExecute)
    [Route("Home/Durum/{kod:int}")]
    public IActionResult Durum(int kod)
    {
        // REST API ve MCP isteklerinde HTML sayfa yerine yalnızca durum kodu döner
        var yol = HttpContext.Features.Get<IStatusCodeReExecuteFeature>()?.OriginalPath ?? "";
        if (yol.StartsWith("/api", StringComparison.OrdinalIgnoreCase) || yol.StartsWith("/mcp", StringComparison.OrdinalIgnoreCase))
        {
            return StatusCode(kod);
        }

        Response.StatusCode = kod;
        ViewBag.Kod = kod;
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
