using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Yardimcilar
{
    public static class RandevuGorunum
    {
        // Randevu durumuna göre Bootstrap rozet rengi.
        public static string DurumRengi(this RandevuDurumu durum) => durum switch
        {
            RandevuDurumu.Bekliyor => "text-bg-warning",
            RandevuDurumu.Onaylandi => "text-bg-primary",
            RandevuDurumu.Reddedildi => "text-bg-danger",
            RandevuDurumu.Tamamlandi => "text-bg-success",
            _ => "text-bg-secondary"
        };
    }
}
