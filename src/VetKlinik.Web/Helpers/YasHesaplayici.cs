namespace VetKlinik.Web.Helpers;

public static class YasHesaplayici
{
    // Örn. "2 yaş 3 ay", "5 aylık", "12 günlük"
    public static string Metin(DateOnly dogumTarihi, DateOnly? bugun = null)
    {
        var simdi = bugun ?? DateOnly.FromDateTime(DateTime.Today);
        var toplamAy = (simdi.Year - dogumTarihi.Year) * 12 + simdi.Month - dogumTarihi.Month;
        if (simdi.Day < dogumTarihi.Day)
        {
            toplamAy--;
        }

        if (toplamAy < 1)
        {
            return $"{Math.Max(0, simdi.DayNumber - dogumTarihi.DayNumber)} günlük";
        }

        var yil = toplamAy / 12;
        var ay = toplamAy % 12;
        if (yil == 0)
        {
            return $"{ay} aylık";
        }

        return ay == 0 ? $"{yil} yaş" : $"{yil} yaş {ay} ay";
    }
}
