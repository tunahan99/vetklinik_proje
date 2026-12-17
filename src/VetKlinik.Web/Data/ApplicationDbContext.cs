using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Models;

namespace VetKlinik.Web.Data;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
    : IdentityDbContext<ApplicationUser>(options)
{
    public DbSet<Klinik> Klinikler => Set<Klinik>();
    public DbSet<Hizmet> Hizmetler => Set<Hizmet>();
    public DbSet<Uzmanlik> Uzmanliklar => Set<Uzmanlik>();
    public DbSet<Veteriner> Veterinerler => Set<Veteriner>();
    public DbSet<VeterinerMusaitlik> VeterinerMusaitlikleri => Set<VeterinerMusaitlik>();
    public DbSet<EvcilHayvan> EvcilHayvanlar => Set<EvcilHayvan>();
    public DbSet<AsiKaydi> AsiKayitlari => Set<AsiKaydi>();
    public DbSet<Randevu> Randevular => Set<Randevu>();
    public DbSet<ApiAnahtari> ApiAnahtarlari => Set<ApiAnahtari>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // SQLite decimal tipini desteklemediği için para ve kilo alanları REAL olarak saklanır.
        // Böylece SUM / ORDER BY gibi işlemler veritabanında çalışabilir.
        configurationBuilder.Properties<decimal>().HaveConversion<double>();
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<Hizmet>(e =>
        {
            e.HasOne(h => h.Klinik)
             .WithMany(k => k.Hizmetler)
             .HasForeignKey(h => h.KlinikId)
             .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Veteriner>(e =>
        {
            e.HasOne(v => v.Klinik)
             .WithMany(k => k.Veterinerler)
             .HasForeignKey(v => v.KlinikId)
             .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(v => v.Kullanici)
             .WithOne()
             .HasForeignKey<Veteriner>(v => v.KullaniciId)
             .OnDelete(DeleteBehavior.SetNull);

            e.HasIndex(v => v.KullaniciId).IsUnique();

            // Çoka-çok ilişkiler: ara tablolar EF Core tarafından oluşturulur.
            e.HasMany(v => v.Uzmanliklar)
             .WithMany(u => u.Veterinerler)
             .UsingEntity(j => j.ToTable("VeterinerUzmanliklari"));

            e.HasMany(v => v.Hizmetler)
             .WithMany(h => h.Veterinerler)
             .UsingEntity(j => j.ToTable("VeterinerHizmetleri"));
        });

        builder.Entity<VeterinerMusaitlik>(e =>
        {
            e.HasOne(m => m.Veteriner)
             .WithMany(v => v.Musaitlikler)
             .HasForeignKey(m => m.VeterinerId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<EvcilHayvan>(e =>
        {
            e.HasOne(h => h.Sahip)
             .WithMany(u => u.EvcilHayvanlar)
             .HasForeignKey(h => h.SahipId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<AsiKaydi>(e =>
        {
            e.HasOne(a => a.EvcilHayvan)
             .WithMany(h => h.AsiKayitlari)
             .HasForeignKey(a => a.EvcilHayvanId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<Randevu>(e =>
        {
            e.HasOne(r => r.EvcilHayvan)
             .WithMany(h => h.Randevular)
             .HasForeignKey(r => r.EvcilHayvanId)
             .OnDelete(DeleteBehavior.Cascade);

            // Geçmiş randevusu olan hekim veya hizmet silinemez.
            e.HasOne(r => r.Veteriner)
             .WithMany(v => v.Randevular)
             .HasForeignKey(r => r.VeterinerId)
             .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(r => r.Hizmet)
             .WithMany()
             .HasForeignKey(r => r.HizmetId)
             .OnDelete(DeleteBehavior.Restrict);

            // Çakışma kontrolünde hekim + zaman aralığına göre sorgu yapılacak.
            e.HasIndex(r => new { r.VeterinerId, r.BaslangicZamani });
        });

        builder.Entity<ApiAnahtari>(e =>
        {
            e.HasOne(a => a.Kullanici)
             .WithMany()
             .HasForeignKey(a => a.KullaniciId)
             .OnDelete(DeleteBehavior.Cascade);

            // Gelen anahtarın özetiyle hızlı arama
            e.HasIndex(a => a.AnahtarOzeti).IsUnique();
        });

        SeedData(builder);
    }

    private static void SeedData(ModelBuilder builder)
    {
        builder.Entity<Klinik>().HasData(new Klinik
        {
            Id = 1,
            Ad = "VetKlinik Merkez",
            Adres = "Serdivan / Sakarya",
            Telefon = "02642950000",
            AcilisSaati = new TimeOnly(9, 0),
            KapanisSaati = new TimeOnly(18, 0)
        });

        builder.Entity<Uzmanlik>().HasData(
            new Uzmanlik { Id = 1, Ad = "Küçük Hayvan" },
            new Uzmanlik { Id = 2, Ad = "Egzotik Hayvan" },
            new Uzmanlik { Id = 3, Ad = "Cerrahi" },
            new Uzmanlik { Id = 4, Ad = "Dermatoloji" },
            new Uzmanlik { Id = 5, Ad = "Dahiliye" },
            new Uzmanlik { Id = 6, Ad = "Diş Hekimliği" });

        builder.Entity<Hizmet>().HasData(
            new Hizmet { Id = 1, KlinikId = 1, Ad = "Genel Muayene", SureDakika = 30, Ucret = 750, Aciklama = "Genel sağlık kontrolü" },
            new Hizmet { Id = 2, KlinikId = 1, Ad = "Aşı Uygulaması", SureDakika = 15, Ucret = 500, Aciklama = "Karma, kuduz, iç-dış parazit vb." },
            new Hizmet { Id = 3, KlinikId = 1, Ad = "Kısırlaştırma", SureDakika = 120, Ucret = 6000, Aciklama = "Ameliyat öncesi kontrol dahil" },
            new Hizmet { Id = 4, KlinikId = 1, Ad = "Diş Temizliği", SureDakika = 60, Ucret = 2500, Aciklama = "Diş taşı temizliği" },
            new Hizmet { Id = 5, KlinikId = 1, Ad = "Tıraş ve Bakım", SureDakika = 90, Ucret = 1200, Aciklama = "Yıkama, tıraş, tırnak kesimi" });
    }
}
