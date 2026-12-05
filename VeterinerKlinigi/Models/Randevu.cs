using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Models
{
    public class Randevu
    {
        public int Id { get; set; }

        public int EvcilHayvanId { get; set; }
        public EvcilHayvan? EvcilHayvan { get; set; }

        public int VeterinerId { get; set; }
        public Veteriner? Veteriner { get; set; }

        public int HizmetId { get; set; }
        public Hizmet? Hizmet { get; set; }

        [Display(Name = "Başlangıç")]
        public DateTime BaslangicZamani { get; set; }

        // Bitiş = Başlangıç + hizmet süresi. Çakışma kontrolü bu iki alanla yapılacak.
        [Display(Name = "Bitiş")]
        public DateTime BitisZamani { get; set; }

        // Süre ve ücret randevu anında hizmetten KOPYALANIR.
        // Böylece admin daha sonra hizmet fiyatını değiştirse bile eski randevular ve ciro raporu bozulmaz.
        [Display(Name = "Süre (dakika)")]
        public int SureDakika { get; set; }

        [Display(Name = "Ücret (₺)")]
        [DataType(DataType.Currency)]
        public decimal Ucret { get; set; }

        [Display(Name = "Durum")]
        public RandevuDurumu Durum { get; set; } = RandevuDurumu.Bekliyor;

        [StringLength(500)]
        [Display(Name = "Sahibin Notu")]
        public string? SahipNotu { get; set; }

        [StringLength(500)]
        [Display(Name = "Red Nedeni")]
        public string? RedNedeni { get; set; }

        [Display(Name = "Oluşturulma Tarihi")]
        public DateTime OlusturulmaTarihi { get; set; } = DateTime.Now;

        // Tamamlanan randevu için hekimin girdiği muayene notu (1-1 ilişki).
        public MuayeneNotu? MuayeneNotu { get; set; }
    }
}
