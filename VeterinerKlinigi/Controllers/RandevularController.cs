using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Dtos;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.Models.ViewModels;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Controllers
{
    // Üyenin (hayvan sahibinin) randevuları: listele, randevu al, detay, iptal.
    // Tüm iş kuralları (çakışma, müsaitlik, "Bekliyor" durumu) RandevuService'te;
    // bu controller sadece formu servise iletir ve sonucu gösterir.
    [Authorize(Roles = Roller.Uye)]
    public class RandevularController : Controller
    {
        private readonly ApplicationDbContext _db;
        private readonly UserManager<ApplicationUser> _kullaniciYoneticisi;
        private readonly IRandevuService _randevuServisi;

        public RandevularController(ApplicationDbContext db, UserManager<ApplicationUser> kullaniciYoneticisi,
                                    IRandevuService randevuServisi)
        {
            _db = db;
            _kullaniciYoneticisi = kullaniciYoneticisi;
            _randevuServisi = randevuServisi;
        }

        private string KullaniciId => _kullaniciYoneticisi.GetUserId(User)!;

        // YETKİ: sadece giriş yapan üyenin hayvanlarına ait randevular.
        private IQueryable<Randevu> BenimRandevularim()
        {
            var kullaniciId = KullaniciId;
            return _db.Randevular
                .Include(r => r.EvcilHayvan)
                .Include(r => r.Hizmet)
                .Include(r => r.Veteriner)
                .Include(r => r.MuayeneNotu)
                .Where(r => r.EvcilHayvan!.SahipId == kullaniciId);
        }

        // ---------------- LİSTE ----------------
        public async Task<IActionResult> Index()
        {
            var randevular = await BenimRandevularim().AsNoTracking()
                .OrderByDescending(r => r.BaslangicZamani)
                .ToListAsync();
            return View(randevular);
        }

        // ---------------- DETAY ----------------
        public async Task<IActionResult> Details(int id)
        {
            var randevu = await BenimRandevularim().AsNoTracking().FirstOrDefaultAsync(r => r.Id == id);
            return randevu == null ? NotFound() : View(randevu);
        }

        // ---------------- RANDEVU AL ----------------
        [HttpGet]
        public async Task<IActionResult> Create(int? evcilHayvanId, int? hizmetId)
        {
            var model = new RandevuFormViewModel
            {
                EvcilHayvanId = evcilHayvanId,
                HizmetId = hizmetId,
                Tarih = DateOnly.FromDateTime(DateTime.Today.AddDays(1))
            };
            await ListeleriDoldurAsync(model);

            if (!((SelectList)ViewBag.Hayvanlar).Any())
            {
                TempData["Hata"] = "Randevu alabilmek için önce bir evcil hayvan eklemelisiniz.";
                return RedirectToAction("Create", "EvcilHayvanlar");
            }

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(RandevuFormViewModel model)
        {
            if (!ModelState.IsValid)
            {
                await ListeleriDoldurAsync(model);
                return View(model);
            }

            var istek = new RandevuOlusturIstegi
            {
                EvcilHayvanId = model.EvcilHayvanId!.Value,
                HizmetId = model.HizmetId!.Value,
                VeterinerId = model.VeterinerId!.Value,
                Baslangic = model.Tarih!.Value.ToDateTime(model.Saat!.Value),
                SahipNotu = model.SahipNotu
            };

            // Çakışma, müsaitlik, klinik saatleri, hayvanın sahipliği... hepsi serviste kontrol edilir.
            var sonuc = await _randevuServisi.RandevuOlusturAsync(istek, KullaniciId);

            if (!sonuc.Basarili)
            {
                // Servisin açıklayıcı Türkçe hata mesajı (ör. "Hekim 10:00-10:30 arasında dolu...")
                ModelState.AddModelError(string.Empty, sonuc.Hata!);
                await ListeleriDoldurAsync(model);
                return View(model);
            }

            var r = sonuc.Veri!;
            TempData["Basari"] = $"Randevu talebiniz alındı ({r.BaslangicZamani:dd.MM.yyyy HH:mm}). " +
                                 "Durumu 'Bekliyor'; hekim onayladığında burada 'Onaylandı' olarak görünecek.";
            return RedirectToAction(nameof(Index));
        }

        // ---------------- AJAX: BOŞ SAATLER ----------------
        // GET /Randevular/UygunSaatler?hizmetId=1&tarih=2026-12-14  ->  JSON
        // Randevu formundaki jQuery kodu bunu çağırır; sayfa yenilenmeden boş saatler listelenir.
        [HttpGet]
        public async Task<IActionResult> UygunSaatler(int hizmetId, DateOnly tarih)
        {
            var sonuc = await _randevuServisi.UygunSaatleriGetirAsync(hizmetId, tarih);
            return sonuc == null ? NotFound() : Json(sonuc);
        }

        // ---------------- İPTAL ----------------
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Iptal(int id)
        {
            var sonuc = await _randevuServisi.IptalEtAsync(id, KullaniciId);
            if (sonuc.Basarili)
                TempData["Basari"] = "Randevunuz iptal edildi.";
            else
                TempData["Hata"] = sonuc.Hata;

            return RedirectToAction(nameof(Index));
        }

        // ---------------- YARDIMCI ----------------
        private async Task ListeleriDoldurAsync(RandevuFormViewModel model)
        {
            var kullaniciId = KullaniciId;
            var tr = new CultureInfo("tr-TR");

            var hayvanlar = await _db.EvcilHayvanlar.AsNoTracking()
                .Where(e => e.SahipId == kullaniciId)
                .OrderBy(e => e.Ad)
                .ToListAsync();

            var hizmetler = await _db.Hizmetler.AsNoTracking()
                .Where(h => h.AktifMi)
                .OrderBy(h => h.Ad)
                .ToListAsync();

            var veterinerler = await _db.Veterinerler.AsNoTracking()
                .OrderBy(v => v.Ad)
                .ToListAsync();

            ViewBag.Hayvanlar = new SelectList(hayvanlar, "Id", "Ad", model.EvcilHayvanId);
            ViewBag.Hizmetler = new SelectList(
                hizmetler.Select(h => new { h.Id, Metin = $"{h.Ad} ({h.SureDakika} dk · {h.Ucret.ToString("N2", tr)} ₺)" }),
                "Id", "Metin", model.HizmetId);
            ViewBag.Veterinerler = new SelectList(
                veterinerler.Select(v => new { v.Id, v.AdSoyad }), "Id", "AdSoyad", model.VeterinerId);
        }
    }
}
