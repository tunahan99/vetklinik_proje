using VetKlinik.Web.Models.Enums;

namespace VetKlinik.Web.Helpers;

public static class RandevuGorunum
{
    // Bootstrap rozet rengi
    public static string Renk(RandevuDurumu durum) => durum switch
    {
        RandevuDurumu.Bekliyor => "warning",
        RandevuDurumu.Onaylandi => "success",
        RandevuDurumu.Reddedildi => "danger",
        RandevuDurumu.Tamamlandi => "primary",
        _ => "secondary"
    };
}
