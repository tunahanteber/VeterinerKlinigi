using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Models
{
    // Tamamlanan her randevu için veterinerin girdiği muayene notu.
    public class MuayeneNotu
    {
        public int Id { get; set; }

        // Her randevunun en fazla bir muayene notu olur (1-1 ilişki).
        public int RandevuId { get; set; }
        public Randevu? Randevu { get; set; }

        [Required(ErrorMessage = "Bulgular / teşhis alanı zorunludur.")]
        [StringLength(1000)]
        [Display(Name = "Bulgular / Teşhis")]
        public string Teshis { get; set; } = string.Empty;

        [StringLength(1000)]
        [Display(Name = "Uygulanan Tedavi")]
        public string? Tedavi { get; set; }

        [StringLength(1000)]
        [Display(Name = "Öneriler")]
        public string? Oneriler { get; set; }

        [Display(Name = "Kayıt Tarihi")]
        public DateTime OlusturulmaTarihi { get; set; } = DateTime.Now;
    }
}
