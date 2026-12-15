using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Web.Dtos;
using VetKlinik.Web.Models;
using VetKlinik.Web.Models.Enums;
using VetKlinik.Web.Services;

namespace VetKlinik.Web.Controllers.Api;

[ApiController]
[Authorize]
[Route("api/randevular")]
[Produces("application/json")]
[Tags("Randevular")]
public class RandevularApiController(IRandevuServisi servis) : ControllerBase
{
    /// <summary>Kullanıcının randevularını listeler (üye: kendi hayvanları, veteriner: kendisine alınanlar, admin: tümü).</summary>
    [HttpGet]
    [ProducesResponseType<List<RandevuDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<List<RandevuDto>>> Listele([FromQuery] RandevuDurumu? durum)
    {
        var randevular = await servis.ListeleAsync(User.Kapsam(), durum);
        return Ok(randevular.Select(r => r.ToDto()).ToList());
    }

    /// <summary>Tek bir randevuyu getirir.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType<RandevuDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<RandevuDto>> Getir(int id)
    {
        var randevu = await servis.GetirAsync(id, User.Kapsam());
        return randevu is null
            ? Problem(statusCode: 404, title: "Randevu bulunamadı", detail: $"{id} numaralı randevu bulunamadı.")
            : Ok(randevu.ToDto());
    }

    /// <summary>"Bekliyor" durumunda yeni randevu oluşturur. Uygun değilse 400 ile nedeni ve alternatif saatleri döner.</summary>
    [HttpPost]
    [Authorize(Roles = Roller.Uye)]
    [Consumes("application/json")]
    [ProducesResponseType<RandevuDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<RandevuDto>> Olustur([FromBody] RandevuOlusturDto dto)
    {
        // [ApiController] model doğrulaması başarısızsa otomatik 400 döner
        var sonuc = await servis.OlusturAsync(new RandevuTalebi(
            dto.EvcilHayvanId!.Value, dto.HizmetId!.Value, dto.VeterinerId!.Value, dto.Baslangic!.Value, dto.SahipNotu), User.Kapsam());

        if (!sonuc.Basarili)
        {
            var problem = new ProblemDetails
            {
                Status = 400,
                Title = "Randevu oluşturulamadı",
                Detail = sonuc.Hata
            };
            problem.Extensions["alternatifSaatler"] = sonuc.AlternatifSaatler.Select(s => s.ToString("HH:mm")).ToList();
            return BadRequest(problem);
        }

        var randevu = await servis.GetirAsync(sonuc.Randevu!.Id, User.Kapsam());
        return CreatedAtAction(nameof(Getir), new { id = randevu!.Id }, randevu.ToDto());
    }
}
