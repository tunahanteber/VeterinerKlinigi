using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Areas.Admin.Models
{
    // Klinik bilgileri + 7 günlük çalışma saatleri tek formda düzenlenir.
    public class KlinikViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Klinik adı zorunludur.")]
        [StringLength(100, ErrorMessage = "Klinik adı en fazla 100 karakter olabilir.")]
        [Display(Name = "Klinik Adı")]
        public string Ad { get; set; } = string.Empty;

        [Required(ErrorMessage = "Adres zorunludur.")]
        [StringLength(250, ErrorMessage = "Adres en fazla 250 karakter olabilir.")]
        [Display(Name = "Adres")]
        public string Adres { get; set; } = string.Empty;

        [Required(ErrorMessage = "Telefon zorunludur.")]
        [Phone(ErrorMessage = "Geçerli bir telefon numarası giriniz.")]
        [StringLength(20)]
        [Display(Name = "Telefon")]
        public string Telefon { get; set; } = string.Empty;

        [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
        [StringLength(100)]
        [Display(Name = "E-posta")]
        public string? Eposta { get; set; }

        public List<CalismaSaatiSatiri> CalismaSaatleri { get; set; } = new();
    }

    public class CalismaSaatiSatiri
    {
        public DayOfWeek Gun { get; set; }

        [Required(ErrorMessage = "Açılış saati zorunludur.")]
        [Display(Name = "Açılış")]
        public TimeOnly AcilisSaati { get; set; }

        [Required(ErrorMessage = "Kapanış saati zorunludur.")]
        [Display(Name = "Kapanış")]
        public TimeOnly KapanisSaati { get; set; }

        [Display(Name = "Kapalı")]
        public bool KapaliMi { get; set; }
    }
}
