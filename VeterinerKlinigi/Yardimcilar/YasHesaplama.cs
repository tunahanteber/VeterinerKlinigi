namespace VeterinerKlinigi.Yardimcilar
{
    public static class YasHesaplama
    {
        // Doğum tarihinden okunabilir yaş: "2 yaş 7 aylık", "5 aylık", "12 günlük"
        public static string YasMetni(DateOnly dogumTarihi)
        {
            var bugun = DateOnly.FromDateTime(DateTime.Today);
            if (dogumTarihi > bugun)
                return "-";

            var toplamAy = (bugun.Year - dogumTarihi.Year) * 12 + (bugun.Month - dogumTarihi.Month);
            if (bugun.Day < dogumTarihi.Day)
                toplamAy--;

            if (toplamAy <= 0)
                return $"{bugun.DayNumber - dogumTarihi.DayNumber} günlük";

            var yil = toplamAy / 12;
            var ay = toplamAy % 12;

            if (yil == 0) return $"{ay} aylık";
            if (ay == 0) return $"{yil} yaşında";
            return $"{yil} yaş {ay} aylık";
        }
    }
}
