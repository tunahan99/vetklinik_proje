using System.Globalization;

namespace VetKlinik.Web.Helpers;

// Ücretlerin ekranda Türkçe yazımla gösterilmesi: 1.200,00 ₺
// (Uygulama kültüründe form girişleri için ondalık ayırıcı "." yapıldığından gösterimde ayrı kültür kullanılır.)
public static class ParaBicimi
{
    private static readonly CultureInfo Turkce = CultureInfo.GetCultureInfo("tr-TR");

    public static string Goster(decimal tutar) => tutar.ToString("N2", Turkce) + " ₺";
}
