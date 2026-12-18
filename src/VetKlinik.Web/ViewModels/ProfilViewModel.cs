using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Web.ViewModels;

public class ProfilViewModel
{
    [Required(ErrorMessage = "{0} zorunludur."), StringLength(50, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Ad")]
    public string Ad { get; set; } = string.Empty;

    [Required(ErrorMessage = "{0} zorunludur."), StringLength(50, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Soyad")]
    public string Soyad { get; set; } = string.Empty;

    [Phone(ErrorMessage = "Geçerli bir telefon numarası girin.")]
    [StringLength(20, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Telefon")]
    public string? Telefon { get; set; }

    // Yalnızca gösterim
    public string Email { get; set; } = string.Empty;
    public IList<string> Roller { get; set; } = [];
}

public class SifreDegistirViewModel
{
    [Required(ErrorMessage = "{0} zorunludur.")]
    [DataType(DataType.Password)]
    [Display(Name = "Mevcut şifre")]
    public string MevcutSifre { get; set; } = string.Empty;

    [Required(ErrorMessage = "{0} zorunludur.")]
    [StringLength(100, MinimumLength = 3, ErrorMessage = "{0} en az {2} karakter olmalıdır.")]
    [DataType(DataType.Password)]
    [Display(Name = "Yeni şifre")]
    public string YeniSifre { get; set; } = string.Empty;

    [Required(ErrorMessage = "{0} zorunludur.")]
    [DataType(DataType.Password)]
    [Compare(nameof(YeniSifre), ErrorMessage = "Şifreler eşleşmiyor.")]
    [Display(Name = "Yeni şifre (tekrar)")]
    public string YeniSifreTekrar { get; set; } = string.Empty;
}
