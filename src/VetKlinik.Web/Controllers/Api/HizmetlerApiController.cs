using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Data;
using VetKlinik.Web.Dtos;

namespace VetKlinik.Web.Controllers.Api;

[ApiController]
[Route("api/hizmetler")]
[Produces("application/json")]
[Tags("Hizmetler")]
public class HizmetlerApiController(ApplicationDbContext db) : ControllerBase
{
    /// <summary>Klinikte sunulan hizmetleri süre ve ücretleriyle listeler.</summary>
    [HttpGet]
    [ProducesResponseType<List<HizmetDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<List<HizmetDto>>> Listele([FromQuery] int? klinikId)
    {
        var hizmetler = await db.Hizmetler
            .Include(h => h.Klinik)
            .Where(h => klinikId == null || h.KlinikId == klinikId)
            .OrderBy(h => h.Ad)
            .AsNoTracking()
            .ToListAsync();

        return Ok(hizmetler.Select(h => h.ToDto()).ToList());
    }
}
