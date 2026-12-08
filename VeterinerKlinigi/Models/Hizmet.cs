using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Models
{
    // Klinikte sunulan hizmetler: muayene, aşı, kısırlaştırma, diş temizliği, tıraş vb.
    public class Hizmet
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Hizmet adı zorunludur.")]
        [StringLength(100, ErrorMessage = "Hizmet adı en fazla 100 karakter olabilir.")]
        [Display(Name = "Hizmet Adı")]
        public string Ad { get; set; } = string.Empty;

        [StringLength(500, ErrorMessage = "Açıklama en fazla 500 karakter olabilir.")]
        [Display(Name = "Açıklama")]
        public string? Aciklama { get; set; }

        // Süre, randevu çakışma hesabında kullanılır.
        [Required(ErrorMessage = "Süre zorunludur.")]
        [Range(5, 480, ErrorMessage = "Süre 5 ile 480 dakika arasında olmalıdır.")]
        [Display(Name = "Süre (dakika)")]
        public int SureDakika { get; set; }

        [Required(ErrorMessage = "Ücret zorunludur.")]
        [Range(0, 1_000_000, ErrorMessage = "Ücret 0 ile 1.000.000 arasında olmalıdır.")]
        [Display(Name = "Ücret (₺)")]
        public decimal Ucret { get; set; }

        [Display(Name = "Aktif mi?")]
        public bool AktifMi { get; set; } = true;

        public int KlinikId { get; set; }
        public Klinik? Klinik { get; set; }

        // Bu hizmeti verebilen veterinerler (çoka-çok ilişki).
        public ICollection<Veteriner> Veterinerler { get; set; } = new List<Veteriner>();
        public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();
    }
}
