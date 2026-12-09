using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Models;

namespace VetKlinik.Web.Data;

// Uygulama başlarken rolleri, admin hesabını ve örnek veteriner hesabını oluşturur.
public static class VeriTohumlayici
{
    public static async Task TohumlaAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var config = scope.ServiceProvider.GetRequiredService<IConfiguration>();

        await db.Database.MigrateAsync();

        foreach (var rol in Roller.Tumu)
        {
            if (!await roleManager.RoleExistsAsync(rol))
            {
                await roleManager.CreateAsync(new IdentityRole(rol));
            }
        }

        // Admin hesabı (bilgiler appsettings.json -> AdminHesabi)
        var adminEmail = config["AdminHesabi:Email"] ?? "ogrencinumarasi@sakarya.edu.tr";
        var adminSifre = config["AdminHesabi:Sifre"] ?? "sau";
        await KullaniciOlusturAsync(userManager, adminEmail, adminSifre, "Sistem", "Yöneticisi", Roller.Admin);

        // Örnek veteriner hesabı ve hekim kaydı
        var vetKullanici = await KullaniciOlusturAsync(
            userManager, "veteriner@vetklinik.com", "vet123", "Ayşe", "Yılmaz", Roller.Veteriner);

        if (!await db.Veterinerler.AnyAsync(v => v.KullaniciId == vetKullanici.Id))
        {
            var veteriner = new Veteriner
            {
                Ad = "Ayşe",
                Soyad = "Yılmaz",
                Telefon = "05550000000",
                KlinikId = 1,
                KullaniciId = vetKullanici.Id,
                Uzmanliklar = await db.Uzmanliklar.Where(u => u.Id == 1 || u.Id == 4).ToListAsync(),
                Hizmetler = await db.Hizmetler.Where(h => h.Id == 1 || h.Id == 2 || h.Id == 5).ToListAsync()
            };

            // Hafta içi 09:00 - 17:00 müsait
            foreach (var gun in new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday })
            {
                veteriner.Musaitlikler.Add(new VeterinerMusaitlik
                {
                    Gun = gun,
                    BaslangicSaati = new TimeOnly(9, 0),
                    BitisSaati = new TimeOnly(17, 0)
                });
            }

            db.Veterinerler.Add(veteriner);
            await db.SaveChangesAsync();
        }
    }

    private static async Task<ApplicationUser> KullaniciOlusturAsync(
        UserManager<ApplicationUser> userManager, string email, string sifre, string ad, string soyad, string rol)
    {
        var kullanici = await userManager.FindByEmailAsync(email);
        if (kullanici is null)
        {
            kullanici = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                Ad = ad,
                Soyad = soyad
            };

            var sonuc = await userManager.CreateAsync(kullanici, sifre);
            if (!sonuc.Succeeded)
            {
                var hatalar = string.Join(", ", sonuc.Errors.Select(e => e.Description));
                throw new InvalidOperationException($"{email} kullanıcısı oluşturulamadı: {hatalar}");
            }
        }

        if (!await userManager.IsInRoleAsync(kullanici, rol))
        {
            await userManager.AddToRoleAsync(kullanici, rol);
        }

        return kullanici;
    }
}
