using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Areas.Admin.Models
{
    // Veteriner ekleme/düzenleme formu: kişisel bilgiler + giriş hesabı + uzmanlıklar + hizmetler + müsaitlik.
    // IValidatableObject: birden fazla alanı birlikte kontrol eden özel doğrulama kuralları için.
    public class VeterinerFormViewModel : IValidatableObject
    {
        public int Id { get; set; }

        [StringLength(30, ErrorMessage = "Unvan en fazla 30 karakter olabilir.")]
        [Display(Name = "Unvan")]
        public string? Unvan { get; set; }

        [Required(ErrorMessage = "Ad zorunludur.")]
        [StringLength(50, ErrorMessage = "Ad en fazla 50 karakter olabilir.")]
        [Display(Name = "Ad")]
        public string Ad { get; set; } = string.Empty;

        [Required(ErrorMessage = "Soyad zorunludur.")]
        [StringLength(50, ErrorMessage = "Soyad en fazla 50 karakter olabilir.")]
        [Display(Name = "Soyad")]
        public string Soyad { get; set; } = string.Empty;

        [Phone(ErrorMessage = "Geçerli bir telefon numarası giriniz.")]
        [StringLength(20)]
        [Display(Name = "Telefon")]
        public string? Telefon { get; set; }

        [StringLength(1000, ErrorMessage = "En fazla 1000 karakter yazabilirsiniz.")]
        [Display(Name = "Hakkında")]
        public string? Biyografi { get; set; }

        // ---- Giriş hesabı (Veteriner rolünde) ----
        [Required(ErrorMessage = "Giriş e-postası zorunludur.")]
        [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
        [StringLength(100)]
        [Display(Name = "Giriş E-postası")]
        public string Eposta { get; set; } = string.Empty;

        // Yeni veteriner için zorunlu (controller'da kontrol edilir); düzenlemede boş bırakılırsa şifre değişmez.
        [StringLength(100, MinimumLength = 3, ErrorMessage = "Şifre en az 3 karakter olmalıdır.")]
        [DataType(DataType.Password)]
        [Display(Name = "Şifre")]
        public string? Sifre { get; set; }

        // ---- Seçimler ----
        [Display(Name = "Uzmanlık Alanları")]
        public List<int> SecilenUzmanlikIdleri { get; set; } = new();

        [Display(Name = "Verebildiği Hizmetler")]
        public List<int> SecilenHizmetIdleri { get; set; } = new();

        public List<MusaitlikSatiri> Musaitlikler { get; set; } = new();

        // ---- Formdaki seçenek listeleri (sadece ekranda göstermek için; doğrulanmaz) ----
        [ValidateNever]
        public List<Uzmanlik> TumUzmanliklar { get; set; } = new();

        [ValidateNever]
        public List<Hizmet> TumHizmetler { get; set; } = new();

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (SecilenHizmetIdleri.Count == 0)
                yield return new ValidationResult("En az bir hizmet seçmelisiniz.", new[] { nameof(SecilenHizmetIdleri) });

            if (!Musaitlikler.Any(m => m.CalisiyorMu))
                yield return new ValidationResult("En az bir gün için çalışma saati girmelisiniz.", new[] { nameof(Musaitlikler) });

            for (var i = 0; i < Musaitlikler.Count; i++)
            {
                var satir = Musaitlikler[i];
                if (satir.CalisiyorMu && satir.BaslangicSaati >= satir.BitisSaati)
                    yield return new ValidationResult("Bitiş saati başlangıç saatinden sonra olmalıdır.",
                        new[] { $"{nameof(Musaitlikler)}[{i}].{nameof(MusaitlikSatiri.BitisSaati)}" });
            }
        }
    }

    // Haftanın bir günü için müsaitlik satırı (her gün için tek aralık).
    public class MusaitlikSatiri
    {
        public DayOfWeek Gun { get; set; }

        [Display(Name = "Çalışıyor")]
        public bool CalisiyorMu { get; set; }

        [Required(ErrorMessage = "Başlangıç saati zorunludur.")]
        [Display(Name = "Başlangıç")]
        public TimeOnly BaslangicSaati { get; set; }

        [Required(ErrorMessage = "Bitiş saati zorunludur.")]
        [Display(Name = "Bitiş")]
        public TimeOnly BitisSaati { get; set; }
    }
}
