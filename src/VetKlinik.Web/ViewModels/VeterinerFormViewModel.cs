using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Web.ViewModels;

// Veteriner ekleme / düzenleme formu.
// Entity yerine ViewModel kullanılır çünkü formda seçili uzmanlık/hizmet listeleri ve giriş hesabı bilgileri de vardır.
public class VeterinerFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Ad zorunludur.")]
    [StringLength(50, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Ad")]
    public string Ad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Soyad zorunludur.")]
    [StringLength(50, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Soyad")]
    public string Soyad { get; set; } = string.Empty;

    [Phone(ErrorMessage = "Geçerli bir telefon numarası giriniz.")]
    [StringLength(20, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Telefon")]
    public string? Telefon { get; set; }

    [Required(ErrorMessage = "Klinik seçiniz.")]
    [Display(Name = "Klinik")]
    public int? KlinikId { get; set; }

    [Display(Name = "Uzmanlık Alanları")]
    public List<int> SeciliUzmanlikIdleri { get; set; } = new();

    [Display(Name = "Verebildiği Hizmetler")]
    public List<int> SeciliHizmetIdleri { get; set; } = new();

    // Giriş hesabı (isteğe bağlı). Hekim bu hesapla giriş yapıp kendi randevularını yönetir.
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
    [Display(Name = "Giriş E-postası")]
    public string? Email { get; set; }

    [StringLength(100, MinimumLength = 3, ErrorMessage = "Şifre en az {2} karakter olmalıdır.")]
    [DataType(DataType.Password)]
    [Display(Name = "Şifre")]
    public string? Sifre { get; set; }

    // Düzenleme ekranında hekimin mevcut bir hesabı olup olmadığını gösterir.
    public bool HesabiVar { get; set; }
}
