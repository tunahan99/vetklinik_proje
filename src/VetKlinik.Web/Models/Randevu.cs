using System.ComponentModel.DataAnnotations;
using VetKlinik.Web.Models.Enums;

namespace VetKlinik.Web.Models;

public class Randevu
{
    public int Id { get; set; }

    [Display(Name = "Evcil Hayvan")]
    public int EvcilHayvanId { get; set; }
    public EvcilHayvan? EvcilHayvan { get; set; }

    [Display(Name = "Veteriner")]
    public int VeterinerId { get; set; }
    public Veteriner? Veteriner { get; set; }

    [Display(Name = "Hizmet")]
    public int HizmetId { get; set; }
    public Hizmet? Hizmet { get; set; }

    [Display(Name = "Başlangıç")]
    public DateTime BaslangicZamani { get; set; }

    [Display(Name = "Bitiş")]
    public DateTime BitisZamani { get; set; }

    // Hizmetin süre ve ücreti sonradan değişebileceği için randevu anındaki değerler saklanır.
    [Display(Name = "Süre (dk)")]
    public int SureDakika { get; set; }

    [DataType(DataType.Currency)]
    [Display(Name = "Ücret (TL)")]
    public decimal Ucret { get; set; }

    [Display(Name = "Durum")]
    public RandevuDurumu Durum { get; set; } = RandevuDurumu.Bekliyor;

    [StringLength(500, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Sahip Notu")]
    public string? SahipNotu { get; set; }

    [StringLength(500, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Red Nedeni")]
    public string? RedNedeni { get; set; }

    [StringLength(2000, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Muayene Notu")]
    public string? MuayeneNotu { get; set; }

    [Display(Name = "Oluşturulma Tarihi")]
    public DateTime OlusturmaTarihi { get; set; } = DateTime.Now;

    // Onay / red / tamamlama işleminin ne zaman yapıldığı
    [Display(Name = "Son İşlem Tarihi")]
    public DateTime? DurumGuncellemeTarihi { get; set; }
}
