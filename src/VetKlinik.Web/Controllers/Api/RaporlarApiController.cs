using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Web.Dtos;
using VetKlinik.Web.Models;
using VetKlinik.Web.Services;

namespace VetKlinik.Web.Controllers.Api;

[ApiController]
[Authorize(Roles = Roller.Admin)]
[Route("api/raporlar")]
[Produces("application/json")]
[Tags("Raporlar")]
public class RaporlarApiController(IRaporServisi raporServisi) : ControllerBase
{
    /// <summary>Hizmet türüne göre randevu sayısı ve ciro raporu (yalnızca Admin).</summary>
    /// <param name="baslangic">Başlangıç tarihi (varsayılan: ayın ilk günü)</param>
    /// <param name="bitis">Bitiş tarihi (varsayılan: ayın son günü)</param>
    [HttpGet("hizmetler")]
    [ProducesResponseType<HizmetRaporuDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<HizmetRaporuDto>> HizmetRaporu([FromQuery] DateOnly? baslangic, [FromQuery] DateOnly? bitis)
    {
        var bugun = DateOnly.FromDateTime(DateTime.Today);
        var ilk = baslangic ?? new DateOnly(bugun.Year, bugun.Month, 1);
        var son = bitis ?? ilk.AddMonths(1).AddDays(-1);

        if (son < ilk)
        {
            return Problem(statusCode: 400, title: "Geçersiz tarih aralığı", detail: "Bitiş tarihi başlangıç tarihinden önce olamaz.");
        }

        if (son.DayNumber - ilk.DayNumber > 366)
        {
            return Problem(statusCode: 400, title: "Geçersiz tarih aralığı", detail: "Rapor aralığı en fazla 1 yıl olabilir.");
        }

        return Ok(await raporServisi.HizmetRaporuAsync(ilk, son));
    }
}
