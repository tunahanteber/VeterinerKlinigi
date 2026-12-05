using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Models
{
    // Veteriner uzmanlık alanları: küçük hayvan, egzotik hayvan, cerrahi, dermatoloji vb.
    public class Uzmanlik
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Uzmanlık adı zorunludur.")]
        [StringLength(100)]
        [Display(Name = "Uzmanlık Alanı")]
        public string Ad { get; set; } = string.Empty;

        // Bir uzmanlık birden çok veterinerde olabilir (çoka-çok ilişki).
        public ICollection<Veteriner> Veterinerler { get; set; } = new List<Veteriner>();
    }
}
