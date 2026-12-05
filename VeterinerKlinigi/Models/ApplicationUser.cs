using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.AspNetCore.Identity;

namespace VeterinerKlinigi.Models
{
    // Identity'nin hazır kullanıcı sınıfını (IdentityUser) genişletiyoruz.
    // E-posta, şifre vb. alanlar IdentityUser'dan gelir; biz Ad ve Soyad ekliyoruz.
    public class ApplicationUser : IdentityUser
    {
        [StringLength(50)]
        [Display(Name = "Ad")]
        public string Ad { get; set; } = string.Empty;

        [StringLength(50)]
        [Display(Name = "Soyad")]
        public string Soyad { get; set; } = string.Empty;

        // Veritabanına yazılmaz, sadece ekranda göstermek için.
        [NotMapped]
        public string AdSoyad => $"{Ad} {Soyad}".Trim();

        // Bir hayvan sahibinin birden fazla evcil hayvanı olabilir (1-N ilişki).
        public ICollection<EvcilHayvan> EvcilHayvanlar { get; set; } = new List<EvcilHayvan>();
    }
}
