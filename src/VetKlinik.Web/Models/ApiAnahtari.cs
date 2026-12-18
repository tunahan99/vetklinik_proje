using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Web.Models;

// Kullanıcının MCP istemcisi (Claude Desktop, VS Code, MCP Inspector) veya REST API için ürettiği kişisel anahtar.
// Anahtarın kendisi saklanmaz; yalnızca SHA-256 özeti tutulur.
public class ApiAnahtari
{
    public int Id { get; set; }

    public string KullaniciId { get; set; } = string.Empty;
    public ApplicationUser? Kullanici { get; set; }

    [Required(ErrorMessage = "Anahtar adı zorunludur.")]
    [StringLength(50, ErrorMessage = "Anahtar adı en fazla {1} karakter olabilir.")]
    [Display(Name = "Anahtar Adı")]
    public string Ad { get; set; } = string.Empty;

    // Listede anahtarı tanımak için ilk birkaç karakter (örn. "vk_3fA9b2")
    [StringLength(12, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    public string Onek { get; set; } = string.Empty;

    [StringLength(64, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    public string AnahtarOzeti { get; set; } = string.Empty;

    public DateTime OlusturmaTarihi { get; set; } = DateTime.Now;
    public DateTime? SonKullanimTarihi { get; set; }
}
