using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Models
{
    // Kliniğin haftanın her günü için açılış-kapanış saati (7 satır).
    public class KlinikCalismaSaati
    {
        public int Id { get; set; }

        public int KlinikId { get; set; }
        public Klinik? Klinik { get; set; }

        [Display(Name = "Gün")]
        public DayOfWeek Gun { get; set; }

        [Display(Name = "Açılış Saati")]
        [DataType(DataType.Time)]
        public TimeOnly AcilisSaati { get; set; }

        [Display(Name = "Kapanış Saati")]
        [DataType(DataType.Time)]
        public TimeOnly KapanisSaati { get; set; }

        [Display(Name = "Kapalı mı?")]
        public bool KapaliMi { get; set; }
    }
}
