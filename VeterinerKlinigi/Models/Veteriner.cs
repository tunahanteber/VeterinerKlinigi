using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VeterinerKlinigi.Models
{
    public class Veteriner
    {
        public int Id { get; set; }

        [StringLength(30)]
        [Display(Name = "Unvan")]
        public string? Unvan { get; set; } // Örn: "Vet. Hek.", "Doç. Dr."

        [Required(ErrorMessage = "Ad zorunludur.")]
        [StringLength(50)]
        [Display(Name = "Ad")]
        public string Ad { get; set; } = string.Empty;

        [Required(ErrorMessage = "Soyad zorunludur.")]
        [StringLength(50)]
        [Display(Name = "Soyad")]
        public string Soyad { get; set; } = string.Empty;

        [Phone(ErrorMessage = "Geçerli bir telefon numarası giriniz.")]
        [StringLength(20)]
        [Display(Name = "Telefon")]
        public string? Telefon { get; set; }

        [StringLength(1000)]
        [Display(Name = "Hakkında")]
        public string? Biyografi { get; set; }

        [NotMapped]
        public string AdSoyad => $"{Unvan} {Ad} {Soyad}".Trim();

        public int KlinikId { get; set; }
        public Klinik? Klinik { get; set; }

        // Veterinerin sisteme giriş yaptığı kullanıcı hesabı (Veteriner rolünde).
        // Bu sayede veteriner giriş yaptığında sadece KENDİ randevularını görebilecek.
        public string? KullaniciId { get; set; }
        public ApplicationUser? Kullanici { get; set; }

        // Çoka-çok ilişkiler: EF Core ara tabloları otomatik oluşturur.
        public ICollection<Uzmanlik> Uzmanliklar { get; set; } = new List<Uzmanlik>();
        public ICollection<Hizmet> Hizmetler { get; set; } = new List<Hizmet>();

        public ICollection<MusaitlikSaati> MusaitlikSaatleri { get; set; } = new List<MusaitlikSaati>();
        public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();
    }
}
