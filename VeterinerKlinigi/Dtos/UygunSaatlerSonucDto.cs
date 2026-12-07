namespace VeterinerKlinigi.Dtos
{
    // DTO (Data Transfer Object): dışarıya (sayfa, API, MCP) gönderilen sade veri.
    // Entity'leri doğrudan döndürmek yerine sadece gereken alanları taşırız.

    // "Şu hizmet için şu tarihte kim, hangi saatlerde boş?" sorusunun cevabı.
    public class UygunSaatlerSonucDto
    {
        public int HizmetId { get; set; }
        public string HizmetAdi { get; set; } = string.Empty;
        public int SureDakika { get; set; }
        public decimal Ucret { get; set; }
        public DateOnly Tarih { get; set; }

        // Boş saat yoksa nedenini açıklar (ör. "Klinik bu gün kapalı.")
        public string? Bilgi { get; set; }

        public List<UygunHekimDto> Hekimler { get; set; } = new();
    }

    public class UygunHekimDto
    {
        public int VeterinerId { get; set; }
        public string VeterinerAdi { get; set; } = string.Empty;
        public List<string> Uzmanliklar { get; set; } = new();
        public List<TimeOnly> BosSaatler { get; set; } = new();
    }
}
