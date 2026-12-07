namespace VeterinerKlinigi.Dtos
{
    // Bir evcil hayvanın geçmiş ve yaklaşan aşıları.
    public class AsiTakvimiDto
    {
        public int EvcilHayvanId { get; set; }
        public string HayvanAdi { get; set; } = string.Empty;
        public string Tur { get; set; } = string.Empty;

        public List<AsiKaydiDto> GecmisAsilar { get; set; } = new();
        public List<AsiKaydiDto> YaklasanAsilar { get; set; } = new();

        // En yakın tarihli sonraki doz ("Pamuk'un bir sonraki aşısı ne zaman?" sorusunun cevabı).
        public AsiKaydiDto? SiradakiAsi { get; set; }
    }

    public class AsiKaydiDto
    {
        public int Id { get; set; }
        public string AsiAdi { get; set; } = string.Empty;
        public DateOnly YapilmaTarihi { get; set; }
        public DateOnly? SonrakiDozTarihi { get; set; }

        // Sonraki doza kaç gün kaldı (negatifse gecikmiş).
        public int? KalanGun { get; set; }
        public bool GecikmisMi { get; set; }
    }
}
