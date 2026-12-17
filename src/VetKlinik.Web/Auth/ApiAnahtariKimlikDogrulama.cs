using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using VetKlinik.Web.Models;
using VetKlinik.Web.Services;

namespace VetKlinik.Web.Auth;

// "Authorization: Bearer vk_..." başlığındaki kişisel API anahtarıyla kimlik doğrulama.
// Anahtar geçerliyse sahibinin kimliği ve rolleri (Admin / Veteriner / Uye) isteğe eklenir.
public class ApiAnahtariKimlikDogrulama(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder,
    IApiAnahtariServisi anahtarServisi,
    UserManager<ApplicationUser> userManager,
    IUserClaimsPrincipalFactory<ApplicationUser> claimsFactory)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string SemaAdi = "ApiAnahtari";

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var baslik = Request.Headers.Authorization.ToString();
        if (!baslik.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
        {
            return AuthenticateResult.NoResult();
        }

        var anahtar = await anahtarServisi.DogrulaAsync(baslik["Bearer ".Length..].Trim());
        if (anahtar is null)
        {
            return AuthenticateResult.Fail("Geçersiz veya iptal edilmiş API anahtarı.");
        }

        var kullanici = await userManager.FindByIdAsync(anahtar.KullaniciId);
        if (kullanici is null)
        {
            return AuthenticateResult.Fail("Anahtarın sahibi bulunamadı.");
        }

        // Identity'nin ürettiği claim'ler (kullanıcı id, ad, roller) bu şema adıyla kullanılır
        var principal = await claimsFactory.CreateAsync(kullanici);
        var kimlik = new ClaimsIdentity(principal.Claims, SemaAdi);
        return AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(kimlik), SemaAdi));
    }

    protected override Task HandleChallengeAsync(AuthenticationProperties properties)
    {
        Response.StatusCode = StatusCodes.Status401Unauthorized;
        Response.Headers.WWWAuthenticate = "Bearer";
        return Task.CompletedTask;
    }
}
