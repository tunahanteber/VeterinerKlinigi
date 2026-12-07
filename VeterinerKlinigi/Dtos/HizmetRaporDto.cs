namespace VeterinerKlinigi.Dtos
{
    // Hizmet türüne göre randevu sayısı ve ciro raporu satırı.
    public class HizmetRaporDto
    {
        public int HizmetId { get; set; }
        public string HizmetAdi { get; set; } = string.Empty;
        public int ToplamRandevu { get; set; }
        public int TamamlananRandevu { get; set; }

        // Ciro: onaylanmış + tamamlanmış randevuların ücret toplamı.
        // (Bekleyen, reddedilen ve iptal edilen randevular ciroya dahil edilmez.)
        public decimal Ciro { get; set; }
    }
}
