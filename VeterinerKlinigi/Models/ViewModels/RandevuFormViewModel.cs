using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Models.ViewModels
{
    // Üyenin randevu alma formu. Tarih ve saat ayrı alanlardır; controller bunları birleştirip
    // servis katmanının beklediği RandevuOlusturIstegi'ne çevirir.
    public class RandevuFormViewModel
    {
        [Required(ErrorMessage = "Evcil hayvan seçiniz.")]
        [Display(Name = "Evcil Hayvan")]
        public int? EvcilHayvanId { get; set; }

        [Required(ErrorMessage = "Hizmet seçiniz.")]
        [Display(Name = "Hizmet")]
        public int? HizmetId { get; set; }

        [Required(ErrorMessage = "Tarih seçiniz.")]
        [DataType(DataType.Date)]
        [Display(Name = "Tarih")]
        public DateOnly? Tarih { get; set; }

        [Required(ErrorMessage = "Veteriner hekim seçiniz.")]
        [Display(Name = "Veteriner Hekim")]
        public int? VeterinerId { get; set; }

        [Required(ErrorMessage = "Saat seçiniz.")]
        [DataType(DataType.Time)]
        [Display(Name = "Saat")]
        public TimeOnly? Saat { get; set; }

        [StringLength(500, ErrorMessage = "Not en fazla 500 karakter olabilir.")]
        [Display(Name = "Notunuz (isteğe bağlı)")]
        public string? SahipNotu { get; set; }
    }
}
