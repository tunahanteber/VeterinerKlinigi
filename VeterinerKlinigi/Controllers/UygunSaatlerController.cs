using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Dtos;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Controllers
{
    // Herkese açık sayfa: "Hangi gün, hangi hizmet için kim, saat kaçta boş?"
    // Hesaplamayı controller yapmaz; RandevuService yapar. Controller sadece sonucu sayfaya taşır.
    public class UygunSaatlerController : Controller
    {
        private readonly IRandevuService _randevuServisi;
        private readonly ApplicationDbContext _db;

        public UygunSaatlerController(IRandevuService randevuServisi, ApplicationDbContext db)
        {
            _randevuServisi = randevuServisi;
            _db = db;
        }

        // GET /UygunSaatler?hizmetId=1&tarih=2026-12-08
        public async Task<IActionResult> Index(int? hizmetId, DateOnly? tarih)
        {
            var secilenTarih = tarih ?? DateOnly.FromDateTime(DateTime.Today.AddDays(1));

            var hizmetler = await _db.Hizmetler.AsNoTracking()
                .Where(h => h.AktifMi)
                .OrderBy(h => h.Ad)
                .ToListAsync();

            ViewBag.Hizmetler = new SelectList(hizmetler, "Id", "Ad", hizmetId);
            ViewBag.Tarih = secilenTarih;

            UygunSaatlerSonucDto? sonuc = null;
            if (hizmetId.HasValue)
                sonuc = await _randevuServisi.UygunSaatleriGetirAsync(hizmetId.Value, secilenTarih);

            return View(sonuc);
        }
    }
}
