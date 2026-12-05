using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Models
{
    // Veterinerin haftalık müsaitlik aralıkları. Örn: Pazartesi 09:00 - 13:00.
    // Hayvan sahipleri yalnızca bu aralıklara randevu alabilecek.
    public class MusaitlikSaati
    {
        public int Id { get; set; }

        public int VeterinerId { get; set; }
        public Veteriner? Veteriner { get; set; }

        [Display(Name = "Gün")]
        public DayOfWeek Gun { get; set; }

        [Display(Name = "Başlangıç Saati")]
        [DataType(DataType.Time)]
        public TimeOnly BaslangicSaati { get; set; }

        [Display(Name = "Bitiş Saati")]
        [DataType(DataType.Time)]
        public TimeOnly BitisSaati { get; set; }
    }
}
