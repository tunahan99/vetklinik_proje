namespace VetKlinik.Web.Helpers;

public static class GunAdlari
{
    // Pazartesiden başlayan sıralama (DayOfWeek enum'u Pazar ile başlar)
    public static readonly DayOfWeek[] HaftaSirasi =
    [
        DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday,
        DayOfWeek.Friday, DayOfWeek.Saturday, DayOfWeek.Sunday
    ];

    public static string Turkce(DayOfWeek gun) => gun switch
    {
        DayOfWeek.Monday => "Pazartesi",
        DayOfWeek.Tuesday => "Salı",
        DayOfWeek.Wednesday => "Çarşamba",
        DayOfWeek.Thursday => "Perşembe",
        DayOfWeek.Friday => "Cuma",
        DayOfWeek.Saturday => "Cumartesi",
        _ => "Pazar"
    };

    // Sıralama için: Pazartesi = 0 ... Pazar = 6
    public static int SiraNo(DayOfWeek gun) => ((int)gun + 6) % 7;
}
