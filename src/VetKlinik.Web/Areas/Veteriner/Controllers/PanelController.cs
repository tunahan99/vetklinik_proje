using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Data;
using VetKlinik.Web.Models;
using VetKlinik.Web.Models.Enums;
using VetKlinik.Web.Services;

namespace VetKlinik.Web.Areas.VeterinerPaneli.Controllers;

public sealed record PanelOzeti(
    Models.Veteriner? Hekim,
    List<Randevu> OnayBekleyen,
    List<Randevu> Bugun,
    List<Randevu> NotBekleyen,
    List<Randevu> Yaklasan,
    int TamamlananSayisi);

// Veteriner hekimin kendi randevularını yönettiği panel
[Area("Veteriner")]
[Authorize(Roles = Roller.Veteriner)]
public class PanelController(IRandevuServisi randevuServisi, ApplicationDbContext db) : Controller
{
    public async Task<IActionResult> Index()
    {
        var kapsam = User.Kapsam();
        var hekim = await db.Veterinerler
            .Include(v => v.Klinik)
            .Include(v => v.Musaitlikler)
            .AsNoTracking()
            .FirstOrDefaultAsync(v => v.KullaniciId == kapsam.KullaniciId);

        // Servis, veterinere yalnızca kendi randevularını (ve kendi hayvanlarınınkini) döndürür
        var randevular = (await randevuServisi.ListeleAsync(kapsam))
            .Where(r => r.VeterinerId == hekim?.Id)
            .OrderBy(r => r.BaslangicZamani)
            .ToList();

        var simdi = DateTime.Now;
        var bugun = DateTime.Today;

        return View(new PanelOzeti(
            hekim,
            OnayBekleyen: randevular.Where(r => r.Durum == RandevuDurumu.Bekliyor && r.BaslangicZamani > simdi).ToList(),
            Bugun: randevular.Where(r => r.BaslangicZamani.Date == bugun
                                         && r.Durum is RandevuDurumu.Onaylandi or RandevuDurumu.Tamamlandi).ToList(),
            NotBekleyen: randevular.Where(r => r.Durum == RandevuDurumu.Onaylandi && r.BaslangicZamani <= simdi).ToList(),
            Yaklasan: randevular.Where(r => r.Durum == RandevuDurumu.Onaylandi
                                            && r.BaslangicZamani.Date > bugun
                                            && r.BaslangicZamani < bugun.AddDays(8)).ToList(),
            TamamlananSayisi: randevular.Count(r => r.Durum == RandevuDurumu.Tamamlandi)));
    }
}
