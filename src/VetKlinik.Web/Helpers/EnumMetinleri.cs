using System.ComponentModel.DataAnnotations;
using System.Reflection;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace VetKlinik.Web.Helpers;

public static class EnumMetinleri
{
    // Enum değerinin [Display(Name = "...")] metnini döndürür (örn. Kopek -> "Köpek")
    public static string Goster<T>(T deger) where T : struct, Enum
    {
        var alan = typeof(T).GetField(deger.ToString());
        return alan?.GetCustomAttribute<DisplayAttribute>()?.GetName() ?? deger.ToString();
    }

    // Enum değerlerinden Türkçe metinli açılır liste (select) öğeleri üretir
    public static IEnumerable<SelectListItem> SecimListesi<T>(T? secili = null) where T : struct, Enum =>
        Enum.GetValues<T>().Select(d => new SelectListItem(
            Goster(d), Convert.ToInt32(d).ToString(), secili.HasValue && d.Equals(secili.Value)));
}
