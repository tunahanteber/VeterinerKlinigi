using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Areas.Admin.Models;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class PanelController : AdminControllerBase
    {
        private readonly ApplicationDbContext _db;
        private readonly UserManager<ApplicationUser> _kullaniciYoneticisi;

        public PanelController(ApplicationDbContext db, UserManager<ApplicationUser> kullaniciYoneticisi)
        {
            _db = db;
            _kullaniciYoneticisi = kullaniciYoneticisi;
        }

        // GET /Admin  veya  /Admin/Panel
        public async Task<IActionResult> Index()
        {
            var bugun = DateTime.Today;
            var yarin = bugun.AddDays(1);

            var model = new PanelViewModel
            {
                HizmetSayisi = await _db.Hizmetler.CountAsync(),
                VeterinerSayisi = await _db.Veterinerler.CountAsync(),
                UyeSayisi = (await _kullaniciYoneticisi.GetUsersInRoleAsync(Roller.Uye)).Count,
                EvcilHayvanSayisi = await _db.EvcilHayvanlar.CountAsync(),
                BekleyenRandevuSayisi = await _db.Randevular.CountAsync(r => r.Durum == RandevuDurumu.Bekliyor),
                BugunkuRandevuSayisi = await _db.Randevular.CountAsync(r =>
                    r.BaslangicZamani >= bugun && r.BaslangicZamani < yarin &&
                    (r.Durum == RandevuDurumu.Bekliyor || r.Durum == RandevuDurumu.Onaylandi))
            };

            return View(model);
        }
    }
}
