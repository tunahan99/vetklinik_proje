using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Web.ViewModels;

public class RandevuFormViewModel : IValidatableObject
{
    public const int EnFazlaGunSonra = 90;

    [Required(ErrorMessage = "Evcil hayvan seçiniz.")]
    [Display(Name = "Evcil Hayvan")]
    public int? EvcilHayvanId { get; set; }

    [Required(ErrorMessage = "Hizmet seçiniz.")]
    [Display(Name = "Hizmet")]
    public int? HizmetId { get; set; }

    [Required(ErrorMessage = "Tarih seçiniz.")]
    [DataType(DataType.Date)]
    [Display(Name = "Tarih")]
    public DateOnly? Tarih { get; set; }

    [Required(ErrorMessage = "Veteriner hekim seçiniz.")]
    [Display(Name = "Veteriner Hekim")]
    public int? VeterinerId { get; set; }

    [Required(ErrorMessage = "Saat seçiniz.")]
    [DataType(DataType.Time)]
    [Display(Name = "Saat")]
    public TimeOnly? Saat { get; set; }

    [StringLength(500, ErrorMessage = "Not en fazla {1} karakter olabilir.")]
    [Display(Name = "Notunuz (şikâyet, özel durum vb.)")]
    public string? SahipNotu { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        var bugun = DateOnly.FromDateTime(DateTime.Today);
        if (Tarih < bugun)
        {
            yield return new ValidationResult("Geçmiş bir tarih seçilemez.", [nameof(Tarih)]);
        }
        else if (Tarih > bugun.AddDays(EnFazlaGunSonra))
        {
            yield return new ValidationResult($"En fazla {EnFazlaGunSonra} gün sonrası için randevu alınabilir.", [nameof(Tarih)]);
        }
    }
}
