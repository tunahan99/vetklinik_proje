using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace VetKlinik.Web.Models.Enums;

// JSON'da (REST API ve MCP) sayı yerine ad olarak yazılır
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum RandevuDurumu
{
    [Display(Name = "Bekliyor")]
    Bekliyor = 0,

    [Display(Name = "Onaylandı")]
    Onaylandi = 1,

    [Display(Name = "Reddedildi")]
    Reddedildi = 2,

    [Display(Name = "Tamamlandı")]
    Tamamlandi = 3,

    [Display(Name = "İptal Edildi")]
    IptalEdildi = 4
}
