using System.Security.Claims;
using VetKlinik.Web.Models;

namespace VetKlinik.Web.Services;

// Servis metotlarına "kim adına" işlem yapıldığını taşır.
// MVC, REST API ve MCP aynı yapıyı kullanır; böylece yetki kontrolü tek yerde yapılır.
public sealed record KullaniciKapsami(string KullaniciId, bool Yonetici, bool Veteriner)
{
    public static KullaniciKapsami Olustur(ClaimsPrincipal kullanici) => new(
        kullanici.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new InvalidOperationException("Oturum açmış kullanıcı bulunamadı."),
        kullanici.IsInRole(Roller.Admin),
        kullanici.IsInRole(Roller.Veteriner));
}

public static class KullaniciKapsamiUzantilari
{
    public static KullaniciKapsami Kapsam(this ClaimsPrincipal kullanici) => KullaniciKapsami.Olustur(kullanici);
}
