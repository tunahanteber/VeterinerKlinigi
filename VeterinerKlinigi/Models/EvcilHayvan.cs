using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Models
{
    public class EvcilHayvan
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Hayvanın adı zorunludur.")]
        [StringLength(50, ErrorMessage = "Ad en fazla 50 karakter olabilir.")]
        [Display(Name = "Adı")]
        public string Ad { get; set; } = string.Empty;

        [Display(Name = "Türü")]
        public HayvanTuru Tur { get; set; }

        [StringLength(50)]
        [Display(Name = "Irkı")]
        public string? Irk { get; set; }

        [Display(Name = "Doğum Tarihi")]
        [DataType(DataType.Date)]
        public DateOnly DogumTarihi { get; set; }

        [Range(0.01, 1000, ErrorMessage = "Kilo 0,01 ile 1000 kg arasında olmalıdır.")]
        [Display(Name = "Kilo (kg)")]
        public decimal Kilo { get; set; }

        // İsteğe bağlı fotoğraf: dosya wwwroot/uploads altına kaydedilir, burada yolu tutulur.
        [StringLength(300)]
        [Display(Name = "Fotoğraf")]
        public string? FotografYolu { get; set; }

        // Hayvanın sahibi. Yetki kontrolünde bu alan kullanılacak:
        // bir üye yalnızca SahipId'si kendisi olan hayvanları görebilecek.
        public string SahipId { get; set; } = string.Empty;
        public ApplicationUser? Sahip { get; set; }

        public ICollection<AsiKaydi> AsiKayitlari { get; set; } = new List<AsiKaydi>();
        public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();
    }
}
