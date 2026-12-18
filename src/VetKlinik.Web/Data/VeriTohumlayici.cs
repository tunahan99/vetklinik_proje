using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Models;
using VetKlinik.Web.Models.Enums;

namespace VetKlinik.Web.Data;

// Uygulama başlarken rolleri, admin hesabını, örnek veterinerleri ve örnek üyeyi (evcil hayvanlarıyla) oluşturur.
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
        var adminEmail = config["AdminHesabi:Email"] ?? "b251210385@sakarya.edu.tr";
        var adminSifre = config["AdminHesabi:Sifre"] ?? "sau";
        await KullaniciOlusturAsync(userManager, adminEmail, adminSifre, "Sistem", "Yöneticisi", Roller.Admin);

        // Örnek veteriner hesapları ve hekim kayıtları
        var haftaIci = new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday };

        await VeterinerOlusturAsync(db, userManager, "veteriner@vetklinik.com", "vet123", "Ayşe", "Yılmaz", "05550000000",
            uzmanlikIdleri: [1, 4], hizmetIdleri: [1, 2, 5],
            gunler: haftaIci, baslangic: new TimeOnly(9, 0), bitis: new TimeOnly(17, 0));

        // Egzotik hayvan hekimi: kuş, tavşan, sürüngen gibi hastalar için
        await VeterinerOlusturAsync(db, userManager, "elif.demir@vetklinik.com", "vet123", "Elif", "Demir", "05550000001",
            uzmanlikIdleri: [2, 1], hizmetIdleri: [1, 2, 3],
            gunler: [DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Saturday],
            baslangic: new TimeOnly(10, 0), bitis: new TimeOnly(18, 0));

        // Cerrahi ve diş hekimliği
        await VeterinerOlusturAsync(db, userManager, "burak.sahin@vetklinik.com", "vet123", "Burak", "Şahin", "05550000002",
            uzmanlikIdleri: [3, 6, 5], hizmetIdleri: [1, 4, 5],
            gunler: [DayOfWeek.Monday, DayOfWeek.Wednesday, DayOfWeek.Friday],
            baslangic: new TimeOnly(8, 30), bitis: new TimeOnly(16, 30));

        // Örnek üye ve evcil hayvanları (fotoğraflar wwwroot/img/ornek altında)
        var uye = await KullaniciOlusturAsync(userManager, "uye@vetklinik.com", "uye123", "Can", "Arslan", Roller.Uye);

        if (!await db.EvcilHayvanlar.AnyAsync(h => h.SahipId == uye.Id))
        {
            var bugun = DateOnly.FromDateTime(DateTime.Today);

            var fistik = new EvcilHayvan
            {
                Ad = "Fıstık",
                Tur = HayvanTuru.Kopek,
                Irk = "Fransız Bulldog",
                DogumTarihi = bugun.AddYears(-2).AddMonths(-3),
                Kilo = 11.5m,
                FotografYolu = "/img/ornek/fistik.jpg",
                SahipId = uye.Id
            };
            fistik.AsiKayitlari.Add(new AsiKaydi
            {
                AsiAdi = "Kuduz",
                YapilmaTarihi = bugun.AddMonths(-11),
                SonrakiDozTarihi = bugun.AddDays(20),
                Notlar = "Yıllık tekrar"
            });
            fistik.AsiKayitlari.Add(new AsiKaydi
            {
                AsiAdi = "Karma (DHPPi+L)",
                YapilmaTarihi = bugun.AddMonths(-4),
                SonrakiDozTarihi = bugun.AddMonths(8)
            });

            var duman = new EvcilHayvan
            {
                Ad = "Duman",
                Tur = HayvanTuru.Kedi,
                Irk = "Tekir",
                DogumTarihi = bugun.AddYears(-4).AddMonths(-7),
                Kilo = 4.8m,
                FotografYolu = "/img/ornek/duman.jpg",
                SahipId = uye.Id
            };
            duman.AsiKayitlari.Add(new AsiKaydi
            {
                AsiAdi = "Karma (FVRCP)",
                YapilmaTarihi = bugun.AddMonths(-2),
                SonrakiDozTarihi = bugun.AddMonths(10)
            });

            db.EvcilHayvanlar.AddRange(fistik, duman);
            await db.SaveChangesAsync();
        }
    }

    private static async Task VeterinerOlusturAsync(
        ApplicationDbContext db, UserManager<ApplicationUser> userManager,
        string email, string sifre, string ad, string soyad, string telefon,
        int[] uzmanlikIdleri, int[] hizmetIdleri, DayOfWeek[] gunler, TimeOnly baslangic, TimeOnly bitis)
    {
        var kullanici = await KullaniciOlusturAsync(userManager, email, sifre, ad, soyad, Roller.Veteriner);

        if (await db.Veterinerler.AnyAsync(v => v.KullaniciId == kullanici.Id))
        {
            return;
        }

        var veteriner = new Veteriner
        {
            Ad = ad,
            Soyad = soyad,
            Telefon = telefon,
            KlinikId = 1,
            KullaniciId = kullanici.Id,
            Uzmanliklar = await db.Uzmanliklar.Where(u => uzmanlikIdleri.Contains(u.Id)).ToListAsync(),
            Hizmetler = await db.Hizmetler.Where(h => hizmetIdleri.Contains(h.Id)).ToListAsync()
        };

        foreach (var gun in gunler)
        {
            veteriner.Musaitlikler.Add(new VeterinerMusaitlik { Gun = gun, BaslangicSaati = baslangic, BitisSaati = bitis });
        }

        db.Veterinerler.Add(veteriner);
        await db.SaveChangesAsync();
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
