using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigi.Mcp;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Controllers
{
    // Üyenin yapay zekâ asistanını bağlamak için kişisel MCP erişim anahtarı ürettiği sayfa.
    [Authorize(Roles = Roller.Uye)]
    public class McpErisimController : Controller
    {
        private readonly UserManager<ApplicationUser> _kullaniciYoneticisi;

        public McpErisimController(UserManager<ApplicationUser> kullaniciYoneticisi)
        {
            _kullaniciYoneticisi = kullaniciYoneticisi;
        }

        public async Task<IActionResult> Index()
        {
            var kullanici = await _kullaniciYoneticisi.GetUserAsync(User);
            if (kullanici == null)
                return Challenge();

            ViewBag.AnahtarVar = kullanici.McpAnahtarOzeti != null;
            ViewBag.AnahtarTarihi = kullanici.McpAnahtarTarihi;
            ViewBag.YeniAnahtar = TempData["YeniMcpAnahtari"] as string; // sadece BİR kez gösterilir
            ViewBag.McpAdresi = $"{Request.Scheme}://{Request.Host}/mcp";
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AnahtarOlustur()
        {
            var kullanici = await _kullaniciYoneticisi.GetUserAsync(User);
            if (kullanici == null)
                return Challenge();

            // Yeni anahtar üret; veritabanına sadece özetini yaz. Eski anahtar artık çalışmaz.
            var anahtar = McpAnahtarYardimcisi.Uret();
            kullanici.McpAnahtarOzeti = McpAnahtarYardimcisi.Ozetle(anahtar);
            kullanici.McpAnahtarTarihi = DateTime.Now;
            await _kullaniciYoneticisi.UpdateAsync(kullanici);

            TempData["YeniMcpAnahtari"] = anahtar;
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AnahtarIptal()
        {
            var kullanici = await _kullaniciYoneticisi.GetUserAsync(User);
            if (kullanici == null)
                return Challenge();

            kullanici.McpAnahtarOzeti = null;
            kullanici.McpAnahtarTarihi = null;
            await _kullaniciYoneticisi.UpdateAsync(kullanici);

            TempData["Basari"] = "Erişim anahtarınız iptal edildi. Bağlı asistanlar artık verilerinize erişemez.";
            return RedirectToAction(nameof(Index));
        }
    }
}
