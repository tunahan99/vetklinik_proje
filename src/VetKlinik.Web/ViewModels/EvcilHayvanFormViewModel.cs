using System.ComponentModel.DataAnnotations;
using VetKlinik.Web.Models.Enums;

namespace VetKlinik.Web.ViewModels;

public class EvcilHayvanFormViewModel : IValidatableObject
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Hayvanın adı zorunludur.")]
    [StringLength(50, ErrorMessage = "Ad en fazla {1} karakter olabilir.")]
    [Display(Name = "Adı")]
    public string Ad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Tür seçiniz.")]
    [Display(Name = "Türü")]
    public HayvanTuru? Tur { get; set; }

    [StringLength(50, ErrorMessage = "Irk en fazla {1} karakter olabilir.")]
    [Display(Name = "Irkı")]
    public string? Irk { get; set; }

    [Required(ErrorMessage = "Doğum tarihi zorunludur.")]
    [DataType(DataType.Date)]
    [Display(Name = "Doğum Tarihi")]
    public DateOnly? DogumTarihi { get; set; }

    [Required(ErrorMessage = "Kilo zorunludur.")]
    [Range(0.01, 1000, ErrorMessage = "Kilo 0.01 ile 1000 kg arasında olmalıdır.")]
    [Display(Name = "Kilo (kg)")]
    public decimal? Kilo { get; set; }

    [Display(Name = "Fotoğraf")]
    public IFormFile? Fotograf { get; set; }

    // Düzenlemede mevcut fotoğrafı göstermek / kaldırmak için
    public string? MevcutFotografYolu { get; set; }

    [Display(Name = "Mevcut fotoğrafı kaldır")]
    public bool FotografiKaldir { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        var bugun = DateOnly.FromDateTime(DateTime.Today);
        if (DogumTarihi > bugun)
        {
            yield return new ValidationResult("Doğum tarihi gelecekte olamaz.", [nameof(DogumTarihi)]);
        }
        else if (DogumTarihi < bugun.AddYears(-60))
        {
            yield return new ValidationResult("Doğum tarihi 60 yıldan eski olamaz.", [nameof(DogumTarihi)]);
        }
    }
}
