using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Data;

namespace VetKlinik.Web.ViewComponents;

// Sayfa altındaki klinik iletişim bilgileri (adres, telefon, çalışma saatleri)
public class AltBilgiViewComponent(ApplicationDbContext db) : ViewComponent
{
    public async Task<IViewComponentResult> InvokeAsync() =>
        View(await db.Klinikler.AsNoTracking().OrderBy(k => k.Id).FirstOrDefaultAsync());
}
