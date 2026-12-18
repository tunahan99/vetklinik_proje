using VetKlinik.Web.Models;
using VetKlinik.Web.Services;

namespace VetKlinik.Web.ViewModels;

public class AnaSayfaViewModel
{
    public Klinik? Klinik { get; set; }
    public List<Hizmet> Hizmetler { get; set; } = [];
    public List<Veteriner> Veterinerler { get; set; } = [];

    // Yalnızca "Üye" rolündeki kullanıcı için doldurulur
    public Randevu? SiradakiRandevu { get; set; }
    public List<YaklasanAsi> YaklasanAsilar { get; set; } = [];
}

public sealed record YaklasanAsi(int HayvanId, string HayvanAdi, string AsiAdi, DateOnly Tarih, AsiDurumu Durum);
