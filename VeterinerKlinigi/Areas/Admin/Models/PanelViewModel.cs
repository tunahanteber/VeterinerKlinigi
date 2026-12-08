namespace VeterinerKlinigi.Areas.Admin.Models
{
    // Yönetim paneli ana sayfasındaki özet sayılar.
    public class PanelViewModel
    {
        public int HizmetSayisi { get; set; }
        public int VeterinerSayisi { get; set; }
        public int UyeSayisi { get; set; }
        public int EvcilHayvanSayisi { get; set; }
        public int BekleyenRandevuSayisi { get; set; }
        public int BugunkuRandevuSayisi { get; set; }
    }
}
