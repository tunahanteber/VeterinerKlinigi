using System.Globalization;

namespace VeterinerKlinigi.Yardimcilar
{
    public static class GunUzantilari
    {
        private static readonly CultureInfo Turkce = new("tr-TR");

        // Haftanın günleri Pazartesi'den başlayarak (C#'ta DayOfWeek Pazar'dan başlar).
        public static readonly DayOfWeek[] HaftaninGunleri =
        {
            DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday,
            DayOfWeek.Friday, DayOfWeek.Saturday, DayOfWeek.Sunday
        };

        // DayOfWeek.Monday -> "Pazartesi"
        public static string TurkceAd(this DayOfWeek gun) => Turkce.DateTimeFormat.GetDayName(gun);

        // Sıralama için: Pazartesi = 0 ... Pazar = 6
        public static int HaftaSirasi(this DayOfWeek gun) => ((int)gun + 6) % 7;
    }
}
