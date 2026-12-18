using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Web.Models;

public class AsiKaydi : IValidatableObject
{
    public int Id { get; set; }

    [Display(Name = "Evcil Hayvan")]
    public int EvcilHayvanId { get; set; }
    public EvcilHayvan? EvcilHayvan { get; set; }

    [Required(ErrorMessage = "Aşı adı zorunludur.")]
    [StringLength(100, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Aşı Adı")]
    public string AsiAdi { get; set; } = string.Empty;

    [DataType(DataType.Date)]
    [Display(Name = "Yapıldığı Tarih")]
    public DateOnly YapilmaTarihi { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Sonraki Doz Tarihi")]
    public DateOnly? SonrakiDozTarihi { get; set; }

    [StringLength(500, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Notlar")]
    public string? Notlar { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (YapilmaTarihi > DateOnly.FromDateTime(DateTime.Today))
        {
            yield return new ValidationResult(
                "Aşının yapıldığı tarih gelecekte olamaz.",
                new[] { nameof(YapilmaTarihi) });
        }

        if (SonrakiDozTarihi.HasValue && SonrakiDozTarihi.Value <= YapilmaTarihi)
        {
            yield return new ValidationResult(
                "Sonraki doz tarihi, aşının yapıldığı tarihten sonra olmalıdır.",
                new[] { nameof(SonrakiDozTarihi) });
        }
    }
}
