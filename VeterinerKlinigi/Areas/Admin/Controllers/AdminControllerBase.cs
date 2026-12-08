using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Areas.Admin.Controllers
{
    // Tüm Admin controller'larının ortak atası.
    // [Authorize(Roles = Admin)] -> Admin rolü olmayan kullanıcı bu controller'lara HİÇ giremez
    // (giriş yapmamışsa /Hesap/Giris'e, Üye/Veteriner ise /Hesap/ErisimEngellendi'ye yönlenir).
    [Area("Admin")]
    [Authorize(Roles = Roller.Admin)]
    public abstract class AdminControllerBase : Controller
    {
        protected void BasariMesaji(string mesaj) => TempData["Basari"] = mesaj;
        protected void HataMesaji(string mesaj) => TempData["Hata"] = mesaj;
    }
}
