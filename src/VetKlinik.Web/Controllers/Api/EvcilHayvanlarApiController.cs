using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Web.Dtos;
using VetKlinik.Web.Services;

namespace VetKlinik.Web.Controllers.Api;

[ApiController]
[Authorize]
[Route("api/evcilhayvanlar")]
[Produces("application/json")]
[Tags("Evcil Hayvanlar")]
public class EvcilHayvanlarApiController(IEvcilHayvanServisi servis) : ControllerBase
{
    /// <summary>Oturumdaki kullanıcının erişebildiği evcil hayvanları listeler.</summary>
    [HttpGet]
    [ProducesResponseType<List<EvcilHayvanDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<List<EvcilHayvanDto>>> Listele()
    {
        var hayvanlar = await servis.ListeleAsync(User.Kapsam());
        return Ok(hayvanlar.Select(h => h.ToDto()).ToList());
    }

    /// <summary>Bir evcil hayvanın aşı geçmişini ve yaklaşan (sonraki doz) aşılarını getirir.</summary>
    [HttpGet("{id:int}/asilar")]
    [ProducesResponseType<AsiTakvimiDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AsiTakvimiDto>> AsiTakvimi(int id)
    {
        // Başka bir üyenin hayvanı istenirse servis null döner -> 404
        var takvim = await servis.AsiTakvimiAsync(id, User.Kapsam());
        return takvim is null
            ? Problem(statusCode: 404, title: "Evcil hayvan bulunamadı", detail: $"{id} numaralı evcil hayvan bulunamadı.")
            : Ok(takvim.ToDto());
    }
}
