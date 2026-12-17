using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace VetKlinik.Web.Models.Enums;

// JSON'da (REST API ve MCP) sayı yerine ad olarak yazılır
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum HayvanTuru
{
    [Display(Name = "Kedi")]
    Kedi = 0,

    [Display(Name = "Köpek")]
    Kopek = 1,

    [Display(Name = "Kuş")]
    Kus = 2,

    [Display(Name = "Tavşan")]
    Tavsan = 3,

    [Display(Name = "Kemirgen")]
    Kemirgen = 4,

    [Display(Name = "Sürüngen")]
    Surungen = 5,

    [Display(Name = "Diğer")]
    Diger = 6
}
