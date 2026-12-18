using System.ComponentModel.DataAnnotations;
using VetKlinik.Web.Models.Enums;
using VetKlinik.Web.Services;

namespace VetKlinik.Web.Dtos;

// REST API entity yerine bu DTO'ları döndürür.
// Böylece navigation property döngüleri, şifre özeti gibi hassas alanlar ve gereksiz veriler dışarı çıkmaz.

public sealed record HizmetDto(int Id, string Ad, string? Aciklama, int SureDakika, decimal Ucret, string Klinik);

public sealed record VeterinerDto(int Id, string AdSoyad, string Klinik, IReadOnlyList<string> Uzmanliklar, int HizmetSayisi);

public sealed record MusaitlikDto(string Gun, string Baslangic, string Bitis);

public sealed record VeterinerDetayDto(
    int Id,
    string AdSoyad,
    string? Telefon,
    string Klinik,
    IReadOnlyList<string> Uzmanliklar,
    IReadOnlyList<HizmetDto> Hizmetler,
    IReadOnlyList<MusaitlikDto> Musaitlikler);

public sealed record UygunHekimDto(int VeterinerId, string AdSoyad, IReadOnlyList<string> Uzmanliklar, IReadOnlyList<string> BosSaatler);

public sealed record UygunHekimlerYanitDto(
    int HizmetId,
    string Hizmet,
    int SureDakika,
    DateOnly Tarih,
    IReadOnlyList<UygunHekimDto> Hekimler);

public sealed record EvcilHayvanDto(int Id, string Ad, HayvanTuru Tur, string? Irk, DateOnly DogumTarihi, decimal Kilo, string Yas);

public sealed record AsiKaydiDto(int Id, string AsiAdi, DateOnly YapilmaTarihi, DateOnly? SonrakiDozTarihi, string? Notlar);

public sealed record YaklasanAsiDto(string AsiAdi, DateOnly SonrakiDozTarihi, int KalanGun, AsiDurumu Durum);

public sealed record AsiTakvimiDto(
    int EvcilHayvanId,
    string EvcilHayvan,
    IReadOnlyList<AsiKaydiDto> Gecmis,
    IReadOnlyList<YaklasanAsiDto> SonrakiDozlar);

public sealed record RandevuDto(
    int Id,
    string EvcilHayvan,
    string Hizmet,
    string Veteriner,
    DateTime Baslangic,
    DateTime Bitis,
    int SureDakika,
    decimal Ucret,
    RandevuDurumu Durum,
    string? SahipNotu,
    string? RedNedeni,
    string? MuayeneNotu);

public sealed class RandevuOlusturDto
{
    [Required(ErrorMessage = "EvcilHayvanId zorunludur.")]
    public int? EvcilHayvanId { get; set; }

    [Required(ErrorMessage = "HizmetId zorunludur.")]
    public int? HizmetId { get; set; }

    [Required(ErrorMessage = "VeterinerId zorunludur.")]
    public int? VeterinerId { get; set; }

    [Required(ErrorMessage = "Baslangic zorunludur (örn. 2026-12-21T10:00).")]
    public DateTime? Baslangic { get; set; }

    [StringLength(500, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    public string? SahipNotu { get; set; }
}

public sealed record HizmetRaporSatiriDto(
    int HizmetId,
    string Hizmet,
    int ToplamRandevu,
    int Bekleyen,
    int Onaylanan,
    int Tamamlanan,
    int ReddedilenVeIptal,
    decimal GerceklesenCiro,
    decimal BeklenenCiro);

public sealed record HizmetRaporuDto(
    DateOnly Baslangic,
    DateOnly Bitis,
    int ToplamRandevu,
    decimal ToplamGerceklesenCiro,
    decimal ToplamBeklenenCiro,
    IReadOnlyList<HizmetRaporSatiriDto> Hizmetler);
