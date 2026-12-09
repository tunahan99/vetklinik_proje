namespace VetKlinik.Web.Models;

// Rol adları tek yerde tutulur; [Authorize(Roles = Roller.Admin)] şeklinde kullanılır.
public static class Roller
{
    public const string Admin = "Admin";
    public const string Veteriner = "Veteriner";
    public const string Uye = "Uye";

    public static readonly string[] Tumu = [Admin, Veteriner, Uye];
}
