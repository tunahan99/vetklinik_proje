using Microsoft.AspNetCore.Html;

namespace VetKlinik.Web.Helpers;

// Arayüzde kullanılan küçük satır içi SVG simgeler (harici simge kütüphanesine gerek kalmaz).
// Renk "currentColor" ile yazı renginden alınır.
public static class Ikon
{
    private static readonly Dictionary<string, string> Yollar = new()
    {
        ["pati"] = """<g fill="currentColor" stroke="none"><ellipse cx="12" cy="16.2" rx="4.6" ry="3.8"/><circle cx="5.6" cy="10.4" r="2.1"/><circle cx="9.3" cy="6.4" r="2.2"/><circle cx="14.7" cy="6.4" r="2.2"/><circle cx="18.4" cy="10.4" r="2.1"/></g>""",
        ["saat"] = """<circle cx="12" cy="12" r="9"/><path d="M12 7v5l3.2 2"/>""",
        ["takvim"] = """<rect x="3" y="5" width="18" height="16" rx="2.5"/><path d="M3 10h18M8 3v4M16 3v4"/>""",
        ["konum"] = """<path d="M12 21s-7-6.2-7-11a7 7 0 0 1 14 0c0 4.8-7 11-7 11z"/><circle cx="12" cy="10" r="2.5"/>""",
        ["telefon"] = """<rect x="7" y="2.5" width="10" height="19" rx="2.5"/><path d="M11 18h2"/>""",
        ["kalp"] = """<path d="M12 20s-7.5-4.6-9.2-9.4A4.9 4.9 0 0 1 12 7.3a4.9 4.9 0 0 1 9.2 3.3C19.5 15.4 12 20 12 20z"/>""",
        ["asi"] = """<path d="M15 3l6 6M18 6L8.5 15.5H5.5v-3L15 3M5.5 18.5L3 21M10 8l2 2M12.5 5.5l2 2"/>""",
        ["kullanici"] = """<circle cx="12" cy="8" r="4"/><path d="M4 21a8 8 0 0 1 16 0"/>""",
        ["anahtar"] = """<circle cx="8" cy="15" r="4.5"/><path d="M11.3 11.7L20 3M16.5 6.5l3 3"/>""",
        ["cikis"] = """<path d="M14 4h5v16h-5M10 8l-4 4 4 4M6 12h10"/>""",
        ["onay"] = """<circle cx="12" cy="12" r="9"/><path d="M8 12.5l2.7 2.7L16 9.8"/>""",
        ["yukari"] = """<path d="M12 19V5M6 11l6-6 6 6"/>"""
    };

    public static IHtmlContent Svg(string ad, int boyut = 18, string? sinif = null) =>
        new HtmlString(
            $"""<svg class="vk-ikon {sinif}" width="{boyut}" height="{boyut}" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">{Yollar.GetValueOrDefault(ad, "")}</svg>""");
}
