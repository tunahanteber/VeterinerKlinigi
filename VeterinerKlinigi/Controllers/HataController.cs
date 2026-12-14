using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace VeterinerKlinigi.Controllers
{
    // 404, 403 gibi durum kodlarında varsayılan boş sayfa yerine Türkçe bir hata sayfası gösterir.
    // Program.cs içindeki UseStatusCodePagesWithReExecute("/Hata/{0}") satırı istekleri buraya yönlendirir.
    [AllowAnonymous]
    public class HataController : Controller
    {
        [Route("Hata/{kod:int}")]
        public IActionResult Durum(int kod)
        {
            Response.StatusCode = kod; // Tarayıcıya gerçek durum kodu (ör. 404) gitmeye devam etsin.
            return View(kod);
        }
    }
}
