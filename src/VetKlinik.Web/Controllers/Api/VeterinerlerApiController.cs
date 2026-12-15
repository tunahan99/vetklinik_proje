using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Data;
using VetKlinik.Web.Dtos;
using VetKlinik.Web.Services;

namespace VetKlinik.Web.Controllers.Api;

[ApiController]
[Route("api/veterinerler")]
[Produces("application/json")]
[Tags("Veteriner Hekimler")]
public class VeterinerlerApiController(
    IVeterinerServisi veterinerServisi,
    IRandevuServisi randevuServisi,
    ApplicationDbContext db) : ControllerBase
{
    /// <summary>Tüm veteriner hekimleri listeler; uzmanlık, hizmet veya ada göre filtrelenebilir.</summary>
    [HttpGet]
    [ProducesResponseType<List<VeterinerDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<List<VeterinerDto>>> Listele(
        [FromQuery] int? uzmanlikId, [FromQuery] int? hizmetId, [FromQuery] string? arama)
    {
        var hekimler = await veterinerServisi.ListeleAsync(uzmanlikId, hizmetId, arama);
        return Ok(hekimler.Select(v => v.ToDto()).ToList());
    }

    /// <summary>Bir hekimin detayını (hizmetler ve müsaitlik saatleri) getirir.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType<VeterinerDetayDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<VeterinerDetayDto>> Getir(int id)
    {
        var hekim = await veterinerServisi.GetirAsync(id);
        return hekim is null
            ? Problem(statusCode: 404, title: "Hekim bulunamadı", detail: $"{id} numaralı veteriner hekim yok.")
            : Ok(hekim.ToDetayDto());
    }

    /// <summary>Belirli bir tarihte, seçilen hizmet için boş saati olan hekimleri getirir.</summary>
    /// <param name="hizmetId">Hizmet numarası</param>
    /// <param name="tarih">Tarih (yyyy-MM-dd)</param>
    [HttpGet("uygun")]
    [ProducesResponseType<UygunHekimlerYanitDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<UygunHekimlerYanitDto>> UygunHekimler([FromQuery] int? hizmetId, [FromQuery] DateOnly? tarih)
    {
        if (hizmetId is null || tarih is null)
        {
            return Problem(statusCode: 400, title: "Eksik parametre", detail: "hizmetId ve tarih (yyyy-MM-dd) parametreleri zorunludur.");
        }

        if (tarih < DateOnly.FromDateTime(DateTime.Today))
        {
            return Problem(statusCode: 400, title: "Geçersiz tarih", detail: "Geçmiş bir tarih için uygun hekim sorgulanamaz.");
        }

        var hizmet = await db.Hizmetler.AsNoTracking().FirstOrDefaultAsync(h => h.Id == hizmetId);
        if (hizmet is null)
        {
            return Problem(statusCode: 404, title: "Hizmet bulunamadı", detail: $"{hizmetId} numaralı hizmet yok.");
        }

        // Aynı iş kuralı (müsaitlik + çakışma + hizmet süresi) MVC ekranındaki servisle hesaplanır
        var hekimler = await randevuServisi.UygunSaatlerAsync(hizmet.Id, tarih.Value);

        return Ok(new UygunHekimlerYanitDto(
            hizmet.Id,
            hizmet.Ad,
            hizmet.SureDakika,
            tarih.Value,
            hekimler
                .Where(h => h.Saatler.Count > 0)
                .Select(h => new UygunHekimDto(h.VeterinerId, h.AdSoyad, h.Uzmanliklar, h.Saatler.Select(s => s.ToString("HH:mm")).ToList()))
                .ToList()));
    }
}
