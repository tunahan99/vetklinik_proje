using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Encodings.Web;
using System.Text.Unicode;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using Microsoft.Extensions.WebEncoders;
using ModelContextProtocol;
using Scalar.AspNetCore;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Auth;
using VetKlinik.Web.Data;
using VetKlinik.Web.Mcp;
using VetKlinik.Web.Models;
using VetKlinik.Web.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlite(connectionString, sqlite =>
        // Birden fazla koleksiyon Include edildiğinde satır çoğalmasını önlemek için ayrı sorgular kullanılır
        sqlite.UseQuerySplittingBehavior(QuerySplittingBehavior.SplitQuery)));
builder.Services.AddDatabaseDeveloperPageExceptionFilter();

// Servis katmanı: iş kuralları burada; MVC, REST API ve MCP aynı servisleri kullanır.
builder.Services.AddScoped<IEvcilHayvanServisi, EvcilHayvanServisi>();
builder.Services.AddScoped<IFotografServisi, FotografServisi>();
builder.Services.AddScoped<IRandevuServisi, RandevuServisi>();
builder.Services.AddScoped<IVeterinerServisi, VeterinerServisi>();
builder.Services.AddScoped<IRaporServisi, RaporServisi>();
builder.Services.AddScoped<IApiAnahtariServisi, ApiAnahtariServisi>();

builder.Services.AddDefaultIdentity<ApplicationUser>(options =>
    {
        // E-posta doğrulama servisi olmadığından hesap onayı istenmez.
        options.SignIn.RequireConfirmedAccount = false;
        options.User.RequireUniqueEmail = true;

        // Ödevde admin şifresi "sau" olarak istendiği için şifre kuralları gevşetildi.
        options.Password.RequiredLength = 3;
        options.Password.RequireDigit = false;
        options.Password.RequireLowercase = false;
        options.Password.RequireUppercase = false;
        options.Password.RequireNonAlphanumeric = false;
        options.Password.RequiredUniqueChars = 1;
    })
    .AddRoles<IdentityRole>()
    .AddErrorDescriber<VetKlinik.Web.Auth.TurkceIdentityHatalari>()
    .AddEntityFrameworkStores<ApplicationDbContext>();

// Kimlik doğrulama: tarayıcıdan gelen isteklerde Identity çerezi,
// "Authorization: Bearer vk_..." başlığı taşıyan isteklerde (MCP istemcileri, REST API) kişisel API anahtarı kullanılır.
const string KarmaSema = "CerezVeyaApiAnahtari";
builder.Services.AddAuthentication(options =>
    {
        options.DefaultScheme = KarmaSema;
        options.DefaultAuthenticateScheme = KarmaSema;
        options.DefaultChallengeScheme = KarmaSema;
        options.DefaultForbidScheme = KarmaSema;
    })
    .AddPolicyScheme(KarmaSema, "Çerez veya API anahtarı", options =>
        options.ForwardDefaultSelector = context =>
            context.Request.Headers.Authorization.ToString().StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)
                ? ApiAnahtariKimlikDogrulama.SemaAdi
                : IdentityConstants.ApplicationScheme)
    .AddScheme<AuthenticationSchemeOptions, ApiAnahtariKimlikDogrulama>(ApiAnahtariKimlikDogrulama.SemaAdi, null);

// MCP ucu yalnızca API anahtarıyla çağrılabilir (çerezle gelen tarayıcı istekleri kabul edilmez)
builder.Services.AddAuthorization(options =>
    options.AddPolicy("McpErisimi", policy => policy
        .AddAuthenticationSchemes(ApiAnahtariKimlikDogrulama.SemaAdi)
        .RequireAuthenticatedUser()));

// MCP sunucusu (Streamable HTTP). Stateless: her istek bağımsızdır, sunucuda oturum tutulmaz.
builder.Services.AddHttpContextAccessor();
builder.Services.AddMcpServer(options =>
    {
        options.ServerInfo = new() { Name = "vetklinik", Title = "VetKlinik MCP Sunucusu", Version = "1.0.0" };
        options.ServerInstructions =
            "Veteriner kliniği randevu ve hasta takip sistemi. Randevu almak için önce hizmetleri_listele ile hizmetId'yi, " +
            "uygun_saatler ile boş hekim ve saati bulun, sonra randevu_olustur aracını kullanın. Tarih biçimi yyyy-MM-dd, saat biçimi HH:mm.";
    })
    .WithHttpTransport(options => options.Stateless = true)
    .WithTools<VetKlinikAraclari>(new JsonSerializerOptions(McpJsonUtilities.DefaultOptions)
    {
        // Türkçe karakterler \u00E7 gibi kaçışlarla değil olduğu gibi yazılır
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    });
builder.Services.AddControllersWithViews(options =>
{
    // Model bağlama (binding) hata mesajlarının Türkçesi
    var m = options.ModelBindingMessageProvider;
    m.SetValueMustNotBeNullAccessor(_ => "Bu alan zorunludur.");
    m.SetMissingBindRequiredValueAccessor(alan => $"{alan} alanı zorunludur.");
    m.SetAttemptedValueIsInvalidAccessor((deger, alan) => $"'{deger}' değeri {alan} için geçerli değil.");
    m.SetValueIsInvalidAccessor(deger => $"'{deger}' değeri geçerli değil.");
    m.SetValueMustBeANumberAccessor(alan => $"{alan} alanı sayı olmalıdır.");
    m.SetNonPropertyAttemptedValueIsInvalidAccessor(deger => $"'{deger}' değeri geçerli değil.");
    m.SetUnknownValueIsInvalidAccessor(alan => $"{alan} için girilen değer geçerli değil.");
    m.SetNonPropertyValueMustBeANumberAccessor(() => "Bu alan sayı olmalıdır.");
})
.AddJsonOptions(options =>
{
    // REST API'de enum değerleri sayı yerine ad olarak döner (örn. "Bekliyor")
    options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
});

// REST API hata yanıtları RFC 7807 ProblemDetails biçiminde döner
builder.Services.AddProblemDetails();

// OpenAPI dokümanı (/openapi/v1.json) ve Scalar arayüzü (/scalar)
builder.Services.AddOpenApi(options =>
{
    options.AddDocumentTransformer((doc, _, _) =>
    {
        doc.Info.Title = "VetKlinik REST API";
        doc.Info.Description = "Veteriner Kliniği Randevu ve Hasta Takip Sistemi";
        return Task.CompletedTask;
    });
    // Yalnızca /api ile başlayan uçlar dokümana dahil edilir
    options.ShouldInclude = d => d.RelativePath?.StartsWith("api/") == true;
});

// Türkçe karakterlerin HTML çıktısında &#x...; yerine olduğu gibi yazılması için
builder.Services.Configure<WebEncoderOptions>(options =>
    options.TextEncoderSettings = new TextEncoderSettings(UnicodeRanges.All));

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Identity/Account/Login";
    options.AccessDeniedPath = "/Identity/Account/AccessDenied";

    // REST API isteklerinde giriş sayfasına yönlendirmek yerine 401 / 403 döndürülür
    options.Events.OnRedirectToLogin = context =>
    {
        if (context.Request.Path.StartsWithSegments("/api"))
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return Task.CompletedTask;
        }
        context.Response.Redirect(context.RedirectUri);
        return Task.CompletedTask;
    };
    options.Events.OnRedirectToAccessDenied = context =>
    {
        if (context.Request.Path.StartsWithSegments("/api"))
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return Task.CompletedTask;
        }
        context.Response.Redirect(context.RedirectUri);
        return Task.CompletedTask;
    };
});

// MCP Inspector "Direct" bağlantı modunda tarayıcıdan doğrudan /mcp ucuna istek atar.
// Bunun için yalnızca geliştirme ortamında ve yalnızca Inspector'ın adresine CORS izni verilir.
builder.Services.AddCors(options => options.AddPolicy("McpInspector", politika => politika
    .WithOrigins(builder.Configuration.GetSection("McpInspector:Adresler").Get<string[]>()
                 ?? ["http://localhost:6274", "http://127.0.0.1:6274"])
    .WithMethods("GET", "POST", "DELETE")
    .WithHeaders("authorization", "content-type", "accept", "mcp-protocol-version", "mcp-session-id", "last-event-id")
    .WithExposedHeaders("mcp-session-id", "www-authenticate")));

var app = builder.Build();

// Veritabanını güncelle, rolleri ve varsayılan hesapları oluştur.
await VeriTohumlayici.TohumlaAsync(app.Services);

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

// 404 / 403 gibi gövdesiz durum kodlarında Türkçe bilgi sayfası gösterilir
app.UseStatusCodePagesWithReExecute("/Home/Durum/{0}");

app.UseHttpsRedirection();
// Türkçe kültür kullanılır; ancak ondalık ayırıcı nokta yapılır.
// Böylece "750.50" gibi değerler hem jQuery doğrulamasında hem model binding'de aynı şekilde yorumlanır.
var kultur = (CultureInfo)CultureInfo.GetCultureInfo("tr-TR").Clone();
kultur.NumberFormat.NumberDecimalSeparator = ".";
kultur.NumberFormat.NumberGroupSeparator = ",";
kultur.NumberFormat.CurrencyDecimalSeparator = ".";
kultur.NumberFormat.CurrencyGroupSeparator = ",";
app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture(kultur),
    SupportedCultures = [kultur],
    SupportedUICultures = [kultur],
    RequestCultureProviders = []
});

app.UseRouting();

app.UseCors();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Panel}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapRazorPages()
   .WithStaticAssets();

// MCP ucu: http://localhost:5224/mcp (Authorization: Bearer <API anahtarı>)
var mcpUcu = app.MapMcp("/mcp").RequireAuthorization("McpErisimi");

// Stateless modda sunucudan istemciye ayrı bir bildirim akışı (GET) ve oturum kapatma (DELETE) yoktur.
// MCP belirtimine göre bu durumda 405 dönülmelidir; MCP Inspector gibi istemciler 405'i
// "akış desteklenmiyor" olarak anlayıp yalnızca POST ile devam eder (404 dönülürse bağlantı hatası sayılır).
var mcpGetDelete = app.MapMethods("/mcp", ["GET", "DELETE"], (HttpContext http) =>
    {
        http.Response.Headers.Allow = "POST";
        return Results.StatusCode(StatusCodes.Status405MethodNotAllowed);
    })
    .RequireAuthorization("McpErisimi")
    .ExcludeFromDescription();

if (app.Environment.IsDevelopment())
{
    mcpUcu.RequireCors("McpInspector");
    mcpGetDelete.RequireCors("McpInspector");
}

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference(options => options.WithTitle("VetKlinik REST API"));
}

app.Run();
