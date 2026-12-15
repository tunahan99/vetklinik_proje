using VetKlinik.Web.Helpers;
using VetKlinik.Web.Models;
using VetKlinik.Web.Services;

namespace VetKlinik.Web.Dtos;

// Entity -> DTO dönüşümleri tek yerde
public static class DtoDonusumleri
{
    public static HizmetDto ToDto(this Hizmet h) =>
        new(h.Id, h.Ad, h.Aciklama, h.SureDakika, h.Ucret, h.Klinik?.Ad ?? "");

    public static VeterinerDto ToDto(this Veteriner v) =>
        new(v.Id, v.AdSoyad, v.Klinik?.Ad ?? "", v.Uzmanliklar.Select(u => u.Ad).OrderBy(a => a).ToList(), v.Hizmetler.Count);

    public static VeterinerDetayDto ToDetayDto(this Veteriner v) =>
        new(v.Id, v.AdSoyad, v.Telefon, v.Klinik?.Ad ?? "",
            v.Uzmanliklar.Select(u => u.Ad).OrderBy(a => a).ToList(),
            v.Hizmetler.OrderBy(h => h.Ad).Select(h => h.ToDto()).ToList(),
            v.Musaitlikler
                .OrderBy(m => GunAdlari.SiraNo(m.Gun)).ThenBy(m => m.BaslangicSaati)
                .Select(m => new MusaitlikDto(GunAdlari.Turkce(m.Gun), m.BaslangicSaati.ToString("HH:mm"), m.BitisSaati.ToString("HH:mm")))
                .ToList());

    public static EvcilHayvanDto ToDto(this EvcilHayvan h) =>
        new(h.Id, h.Ad, h.Tur, h.Irk, h.DogumTarihi, h.Kilo, YasHesaplayici.Metin(h.DogumTarihi));

    public static AsiTakvimiDto ToDto(this AsiTakvimi t) =>
        new(t.Hayvan.Id, t.Hayvan.Ad,
            t.Gecmis.Select(a => new AsiKaydiDto(a.Id, a.AsiAdi, a.YapilmaTarihi, a.SonrakiDozTarihi, a.Notlar)).ToList(),
            t.SonrakiDozlar.Select(s => new YaklasanAsiDto(s.Kayit.AsiAdi, s.Kayit.SonrakiDozTarihi!.Value, s.KalanGun ?? 0, s.Durum)).ToList());

    public static RandevuDto ToDto(this Randevu r) =>
        new(r.Id, r.EvcilHayvan?.Ad ?? "", r.Hizmet?.Ad ?? "", r.Veteriner?.AdSoyad ?? "",
            r.BaslangicZamani, r.BitisZamani, r.SureDakika, r.Ucret, r.Durum,
            r.SahipNotu, r.RedNedeni, r.MuayeneNotu);
}
