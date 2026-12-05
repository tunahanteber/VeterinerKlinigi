using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Models
{
    // Evcil hayvanın aşı kayıtları: aşı adı, yapıldığı tarih, bir sonraki doz tarihi.
    public class AsiKaydi
    {
        public int Id { get; set; }

        public int EvcilHayvanId { get; set; }
        public EvcilHayvan? EvcilHayvan { get; set; }

        [Required(ErrorMessage = "Aşı adı zorunludur.")]
        [StringLength(100)]
        [Display(Name = "Aşı Adı")]
        public string AsiAdi { get; set; } = string.Empty;

        [Display(Name = "Yapıldığı Tarih")]
        [DataType(DataType.Date)]
        public DateOnly YapilmaTarihi { get; set; }

        // Boş olabilir: bazı aşıların tekrar dozu yoktur.
        [Display(Name = "Sonraki Doz Tarihi")]
        [DataType(DataType.Date)]
        public DateOnly? SonrakiDozTarihi { get; set; }

        [StringLength(500)]
        [Display(Name = "Notlar")]
        public string? Notlar { get; set; }
    }
}
