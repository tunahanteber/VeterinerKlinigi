using System.ComponentModel.DataAnnotations;
using System.Reflection;

namespace VeterinerKlinigi.Yardimcilar
{
    public static class EnumUzantilari
    {
        // Enum değerinin [Display(Name = "...")] ile verilen Türkçe adını döndürür.
        // Örn: HayvanTuru.Kopek.GorunenAd()  ->  "Köpek"
        public static string GorunenAd(this Enum deger)
        {
            var uye = deger.GetType().GetMember(deger.ToString()).FirstOrDefault();
            return uye?.GetCustomAttribute<DisplayAttribute>()?.GetName() ?? deger.ToString();
        }
    }
}
