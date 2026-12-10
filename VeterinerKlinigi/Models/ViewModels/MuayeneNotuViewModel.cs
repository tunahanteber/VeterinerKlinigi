using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Models.ViewModels
{
    public class MuayeneNotuViewModel
    {
        [Required(ErrorMessage = "Bulgular / teşhis alanı zorunludur.")]
        [StringLength(1000, ErrorMessage = "En fazla 1000 karakter yazabilirsiniz.")]
        [Display(Name = "Bulgular / Teşhis")]
        public string Teshis { get; set; } = string.Empty;

        [StringLength(1000, ErrorMessage = "En fazla 1000 karakter yazabilirsiniz.")]
        [Display(Name = "Uygulanan Tedavi")]
        public string? Tedavi { get; set; }

        [StringLength(1000, ErrorMessage = "En fazla 1000 karakter yazabilirsiniz.")]
        [Display(Name = "Öneriler")]
        public string? Oneriler { get; set; }
    }
}
