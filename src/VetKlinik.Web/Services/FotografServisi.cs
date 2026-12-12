namespace VetKlinik.Web.Services;

public interface IFotografServisi
{
    string? Dogrula(IFormFile dosya);
    Task<string> KaydetAsync(IFormFile dosya);
    void Sil(string? yol);
}

// Evcil hayvan fotoğraflarını wwwroot/uploads/hayvanlar klasörüne kaydeder.
public class FotografServisi(IWebHostEnvironment ortam) : IFotografServisi
{
    private const long MaksimumBoyut = 2 * 1024 * 1024; // 2 MB
    private const string Klasor = "uploads/hayvanlar";

    // Dosyanın gerçekten resim olduğunu ilk baytlarından (imza) kontrol ederiz; uzantıya güvenilmez.
    private static readonly Dictionary<string, byte[][]> Imzalar = new()
    {
        [".jpg"] = [[0xFF, 0xD8, 0xFF]],
        [".jpeg"] = [[0xFF, 0xD8, 0xFF]],
        [".png"] = [[0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]],
        [".webp"] = [[0x52, 0x49, 0x46, 0x46]] // "RIFF"
    };

    public string? Dogrula(IFormFile dosya)
    {
        if (dosya.Length == 0)
        {
            return "Seçilen dosya boş.";
        }

        if (dosya.Length > MaksimumBoyut)
        {
            return "Fotoğraf en fazla 2 MB olabilir.";
        }

        var uzanti = Path.GetExtension(dosya.FileName).ToLowerInvariant();
        if (!Imzalar.TryGetValue(uzanti, out var imzalar))
        {
            return "Yalnızca JPG, PNG veya WEBP dosyası yüklenebilir.";
        }

        using var akis = dosya.OpenReadStream();
        var baslik = new byte[8];
        var okunan = akis.Read(baslik, 0, baslik.Length);
        var gecerli = imzalar.Any(imza => okunan >= imza.Length && baslik.AsSpan(0, imza.Length).SequenceEqual(imza));

        return gecerli ? null : "Dosya içeriği geçerli bir resim değil.";
    }

    public async Task<string> KaydetAsync(IFormFile dosya)
    {
        var klasor = Path.Combine(ortam.WebRootPath, Klasor);
        Directory.CreateDirectory(klasor);

        // Kullanıcının verdiği dosya adı kullanılmaz; rastgele ad üretilir.
        var dosyaAdi = $"{Guid.NewGuid():N}{Path.GetExtension(dosya.FileName).ToLowerInvariant()}";
        await using var hedef = File.Create(Path.Combine(klasor, dosyaAdi));
        await dosya.CopyToAsync(hedef);

        return $"/{Klasor}/{dosyaAdi}";
    }

    public void Sil(string? yol)
    {
        if (string.IsNullOrWhiteSpace(yol) || !yol.StartsWith($"/{Klasor}/"))
        {
            return;
        }

        var tamYol = Path.Combine(ortam.WebRootPath, yol.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
        if (File.Exists(tamYol))
        {
            File.Delete(tamYol);
        }
    }
}
