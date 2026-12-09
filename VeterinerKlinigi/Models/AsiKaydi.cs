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
        [StringLength(100, ErrorMessage = "Aşı adı en fazla 100 karakter olabilir.")]
        [Display(Name = "Aşı Adı")]
        public string AsiAdi { get; set; } = string.Empty;

        [Required(ErrorMessage = "Aşının yapıldığı tarih zorunludur.")]
        [Display(Name = "Yapıldığı Tarih")]
        [DataType(DataType.Date)]
        public DateOnly YapilmaTarihi { get; set; }

        // Boş olabilir: bazı aşıların tekrar dozu yoktur.
        [Display(Name = "Sonraki Doz Tarihi")]
        [DataType(DataType.Date)]
        public DateOnly? SonrakiDozTarihi { get; set; }

        [StringLength(500, ErrorMessage = "Not en fazla 500 karakter olabilir.")]
        [Display(Name = "Notlar")]
        public string? Notlar { get; set; }
    }
}
