using Microsoft.AspNetCore.Html;
using VetKlinik.Web.Models.Enums;

namespace VetKlinik.Web.Helpers;

// Evcil hayvan kartında fare üzerine gelince beliren, el çizimi tarzında çizgi film yüz.
// Düz ağız ve gülen ağız ayrı katmanlardır; CSS ile (site.css → .hayvan-tepki) biri gizlenip diğeri gösterilir,
// gözler kırpılır, yanaklar kızarır. Türe göre kulak / gaga / bıyık gibi ayrıntılar değişir.
public static class HayvanYuzu
{
    private const string Cizgi = """stroke="#2b2b2b" stroke-width="3" stroke-linecap="round" stroke-linejoin="round" """;

    public static string Ses(HayvanTuru tur) => tur switch
    {
        HayvanTuru.Kedi => "Miyav!",
        HayvanTuru.Kopek => "Hav hav!",
        HayvanTuru.Kus => "Cik cik!",
        HayvanTuru.Tavsan => "Hop hop!",
        HayvanTuru.Kemirgen => "Çit çit!",
        HayvanTuru.Surungen => "Selam!",
        _ => "Merhaba!"
    };

    public static IHtmlContent Svg(HayvanTuru tur)
    {
        var (renk, arka, on) = tur switch
        {
            HayvanTuru.Kedi => ("#f6b968",
                $"""<path d="M24 44 L27 13 L46 31 Z" fill="#f6b968" {Cizgi}/><path d="M76 44 L73 13 L54 31 Z" fill="#f6b968" {Cizgi}/><path d="M29 36 L30 22 L39 31" fill="#f4a3a3"/><path d="M71 36 L70 22 L61 31" fill="#f4a3a3"/>""",
                $"""<path d="M46 59 L54 59 L50 63 Z" fill="#e8838f" stroke="#2b2b2b" stroke-width="1.2" stroke-linejoin="round"/><path d="M31 60 L13 56 M31 65 L13 67 M69 60 L87 56 M69 65 L87 67" {Cizgi} stroke-width="2"/>"""),
            HayvanTuru.Kopek => ("#e0ac72",
                $"""<ellipse cx="23" cy="52" rx="10" ry="20" transform="rotate(18 23 52)" fill="#8a5a33" {Cizgi}/><ellipse cx="77" cy="52" rx="10" ry="20" transform="rotate(-18 77 52)" fill="#8a5a33" {Cizgi}/>""",
                $"""<ellipse cx="50" cy="59" rx="6" ry="4.2" fill="#2b2b2b"/>"""),
            HayvanTuru.Kus => ("#86d65a",
                $"""<path d="M45 27 Q47 12 52 25 Q56 13 57 28" fill="none" {Cizgi}/>""",
                $"""<path d="M43 57 L57 57 L50 67 Z" fill="#f5a623" {Cizgi} stroke-width="2.5"/>"""),
            HayvanTuru.Tavsan => ("#f4f1ec",
                $"""<ellipse cx="38" cy="17" rx="8" ry="21" fill="#f4f1ec" {Cizgi}/><ellipse cx="62" cy="17" rx="8" ry="21" fill="#f4f1ec" {Cizgi}/><ellipse cx="38" cy="18" rx="3.5" ry="14" fill="#f4a3a3"/><ellipse cx="62" cy="18" rx="3.5" ry="14" fill="#f4a3a3"/>""",
                $"""<path d="M47 59 L53 59 L50 62 Z" fill="#e8838f" stroke="#2b2b2b" stroke-width="1.2" stroke-linejoin="round"/>"""),
            HayvanTuru.Kemirgen => ("#f1c48d",
                $"""<circle cx="27" cy="31" r="10" fill="#f1c48d" {Cizgi}/><circle cx="73" cy="31" r="10" fill="#f1c48d" {Cizgi}/><circle cx="27" cy="31" r="5" fill="#f4a3a3"/><circle cx="73" cy="31" r="5" fill="#f4a3a3"/>""",
                $"""<circle cx="50" cy="59" r="2.6" fill="#e8838f" {Cizgi} stroke-width="1.5"/>"""),
            HayvanTuru.Surungen => ("#9ccc65",
                "",
                """<circle cx="36" cy="38" r="3" fill="#7cb342"/><circle cx="63" cy="35" r="2.5" fill="#7cb342"/><circle cx="56" cy="76" r="2.5" fill="#7cb342"/><circle cx="47" cy="59" r="1.4" fill="#2b2b2b"/><circle cx="53" cy="59" r="1.4" fill="#2b2b2b"/>"""),
            _ => ("#cfa8e6",
                $"""<circle cx="28" cy="32" r="9" fill="#cfa8e6" {Cizgi}/><circle cx="72" cy="32" r="9" fill="#cfa8e6" {Cizgi}/>""",
                """<ellipse cx="50" cy="59" rx="4" ry="3" fill="#2b2b2b"/>""")
        };

        // Kuşta ağız gaganın altında kalır
        var agizY = tur == HayvanTuru.Kus ? 8 : 0;

        return new HtmlString($"""
            <svg class="hayvan-yuz" viewBox="0 0 100 100" aria-hidden="true">
              {arka}
              <circle cx="50" cy="55" r="31" fill="{renk}" {Cizgi}/>
              <ellipse cx="50.5" cy="54.5" rx="32" ry="30" fill="none" stroke="#2b2b2b" stroke-width="1.2" opacity=".45" transform="rotate(-8 50 55)"/>
              <circle class="yanak" cx="32" cy="64" r="5.5" fill="#ff8a8a"/>
              <circle class="yanak" cx="68" cy="64" r="5.5" fill="#ff8a8a"/>
              <g class="gozler">
                <ellipse cx="39" cy="49" rx="3.8" ry="5" fill="#2b2b2b"/>
                <ellipse cx="61" cy="49" rx="3.8" ry="5" fill="#2b2b2b"/>
                <circle cx="40.3" cy="47.2" r="1.3" fill="#fff"/>
                <circle cx="62.3" cy="47.2" r="1.3" fill="#fff"/>
              </g>
              {on}
              <path class="agiz-duz" d="M43 {69 + agizY} Q50 {70 + agizY} 57 {69 + agizY}" fill="none" {Cizgi}/>
              <path class="agiz-gulen" d="M37 {64 + agizY} Q50 {84 + agizY} 63 {64 + agizY} Q50 {71 + agizY} 37 {64 + agizY} Z" fill="#c0392b" {Cizgi} stroke-width="2.5"/>
            </svg>
            """);
    }
}
