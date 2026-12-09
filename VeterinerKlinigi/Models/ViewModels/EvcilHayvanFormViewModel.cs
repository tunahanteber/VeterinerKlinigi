using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace VeterinerKlinigi.Models.ViewModels
{
    // Evcil hayvan ekleme/düzenleme formu.
    // Entity yerine ViewModel kullanıyoruz çünkü formda veritabanında olmayan alanlar var
    // (yüklenen fotoğraf dosyası, "fotoğrafı kaldır" kutusu) ve SahipId'yi formdan ASLA almıyoruz.
    public class EvcilHayvanFormViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Hayvanın adı zorunludur.")]
        [StringLength(50, ErrorMessage = "Ad en fazla 50 karakter olabilir.")]
        [Display(Name = "Adı")]
        public string Ad { get; set; } = string.Empty;

        // Nullable: "-- Tür seçin --" seçili kalırsa "zorunlu" uyarısı çıksın diye.
        [Required(ErrorMessage = "Tür seçiniz.")]
        [Display(Name = "Türü")]
        public HayvanTuru? Tur { get; set; }

        [StringLength(50, ErrorMessage = "Irk en fazla 50 karakter olabilir.")]
        [Display(Name = "Irkı")]
        public string? Irk { get; set; }

        [Required(ErrorMessage = "Doğum tarihi zorunludur.")]
        [DataType(DataType.Date)]
        [Display(Name = "Doğum Tarihi")]
        public DateOnly? DogumTarihi { get; set; }

        [Required(ErrorMessage = "Kilo zorunludur.")]
        [Range(0.01, 1000, ErrorMessage = "Kilo 0,01 ile 1000 kg arasında olmalıdır.")]
        [Display(Name = "Kilo (kg)")]
        public decimal? Kilo { get; set; }

        [Display(Name = "Fotoğraf (isteğe bağlı)")]
        public IFormFile? Fotograf { get; set; }

        // Sadece ekranda göstermek için (düzenlemede mevcut fotoğraf).
        public string? MevcutFotografYolu { get; set; }

        [Display(Name = "Mevcut fotoğrafı kaldır")]
        public bool FotografiKaldir { get; set; }
    }
}
