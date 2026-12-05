using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Models
{
    // Evcil hayvan türleri. Veritabanında sayı olarak (0, 1, 2...) saklanır.
    public enum HayvanTuru
    {
        [Display(Name = "Kedi")] Kedi = 0,
        [Display(Name = "Köpek")] Kopek = 1,
        [Display(Name = "Kuş")] Kus = 2,
        [Display(Name = "Tavşan")] Tavsan = 3,
        [Display(Name = "Hamster / Kemirgen")] Kemirgen = 4,
        [Display(Name = "Sürüngen")] Surungen = 5,
        [Display(Name = "Balık")] Balik = 6,
        [Display(Name = "Diğer")] Diger = 99
    }
}
