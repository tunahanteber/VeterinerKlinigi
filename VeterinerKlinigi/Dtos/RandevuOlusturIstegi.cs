using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Dtos
{
    // Randevu oluşturmak için gereken bilgiler. MVC formu, REST API ve MCP aracı aynı isteği kullanır.
    public class RandevuOlusturIstegi
    {
        [Range(1, int.MaxValue, ErrorMessage = "Evcil hayvan seçiniz.")]
        [Display(Name = "Evcil Hayvan")]
        public int EvcilHayvanId { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Hizmet seçiniz.")]
        [Display(Name = "Hizmet")]
        public int HizmetId { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Veteriner seçiniz.")]
        [Display(Name = "Veteriner")]
        public int VeterinerId { get; set; }

        [Required(ErrorMessage = "Randevu tarihi ve saati zorunludur.")]
        [Display(Name = "Tarih ve Saat")]
        public DateTime Baslangic { get; set; }

        [StringLength(500, ErrorMessage = "Not en fazla 500 karakter olabilir.")]
        [Display(Name = "Notunuz (isteğe bağlı)")]
        public string? SahipNotu { get; set; }
    }
}
