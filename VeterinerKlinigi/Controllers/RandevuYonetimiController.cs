using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.Models.ViewModels;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Controllers
{
    // Randevu onay ekranı: Admin TÜM randevuları, Veteriner sadece KENDİ randevularını görür.
    // Onayla / Reddet / Tamamla / Muayene Notu işlemleri RandevuService üzerinden yapılır
    // (servis de "admin mi, değilse bu randevu bu hekime mi ait?" kontrolünü ayrıca yapar).
    [Authorize(Roles = Roller.Admin + "," + Roller.Veteriner)]
    public class RandevuYonetimiController : Controller
    {
        private readonly ApplicationDbContext _db;
        private readonly UserManager<ApplicationUser> _kullaniciYoneticisi;
        private readonly IRandevuService _randevuServisi;
        private readonly IAsiService _asiServisi;

        public RandevuYonetimiController(ApplicationDbContext db, UserManager<ApplicationUser> kullaniciYoneticisi,
                                         IRandevuService randevuServisi, IAsiService asiServisi)
        {
            _db = db;
            _kullaniciYoneticisi = kullaniciYoneticisi;
            _randevuServisi = randevuServisi;
            _asiServisi = asiServisi;
        }

        private string KullaniciId => _kullaniciYoneticisi.GetUserId(User)!;
        private bool AdminMi => User.IsInRole(Roller.Admin);

        // YETKİ: Admin hepsini, Veteriner sadece kendine ait randevuları görür.
        private IQueryable<Randevu> YetkiliRandevular()
        {
            IQueryable<Randevu> sorgu = _db.Randevular
                .Include(r => r.EvcilHayvan).ThenInclude(e => e!.Sahip)
                .Include(r => r.Hizmet)
                .Include(r => r.Veteriner)
                .Include(r => r.MuayeneNotu);

            if (!AdminMi)
            {
                var kullaniciId = KullaniciId;
                sorgu = sorgu.Where(r => r.Veteriner!.KullaniciId == kullaniciId);
            }
            return sorgu;
        }

        // ---------------- LİSTE (LINQ filtreleme) ----------------
        // GET /RandevuYonetimi?durum=Bekliyor&tarih=2026-12-14&veterinerId=2
        public async Task<IActionResult> Index(RandevuDurumu? durum, DateOnly? tarih, int? veterinerId)
        {
            var sorgu = YetkiliRandevular().AsNoTracking();

            if (durum.HasValue)
                sorgu = sorgu.Where(r => r.Durum == durum.Value);

            if (tarih.HasValue)
            {
                var gunBasi = tarih.Value.ToDateTime(TimeOnly.MinValue);
                var gunSonu = gunBasi.AddDays(1);
                sorgu = sorgu.Where(r => r.BaslangicZamani >= gunBasi && r.BaslangicZamani < gunSonu);
            }

            if (AdminMi && veterinerId.HasValue)
                sorgu = sorgu.Where(r => r.VeterinerId == veterinerId.Value);

            // Önce onay bekleyenler, sonra tarihe göre.
            var randevular = await sorgu
                .OrderBy(r => r.Durum == RandevuDurumu.Bekliyor ? 0 : 1)
                .ThenBy(r => r.BaslangicZamani)
                .ToListAsync();

            ViewBag.Durum = durum;
            ViewBag.Tarih = tarih;
            ViewBag.VeterinerId = veterinerId;
            ViewBag.AdminMi = AdminMi;
            if (AdminMi)
            {
                var veterinerler = await _db.Veterinerler.AsNoTracking().OrderBy(v => v.Ad).ToListAsync();
                ViewBag.Veterinerler = new SelectList(veterinerler.Select(v => new { v.Id, v.AdSoyad }), "Id", "AdSoyad", veterinerId);
            }

            return View(randevular);
        }

        // ---------------- DETAY ----------------
        public async Task<IActionResult> Details(int id)
        {
            var randevu = await YetkiliRandevular().AsNoTracking().FirstOrDefaultAsync(r => r.Id == id);
            if (randevu == null)
                return NotFound();

            // Hekim muayene sırasında hayvanın aşı durumunu da görsün (aynı AsiService).
            ViewBag.AsiTakvimi = await _asiServisi.AsiTakvimiGetirAsync(randevu.EvcilHayvanId, null);
            return View(randevu);
        }

        // ---------------- ONAYLA ----------------
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Onayla(int id)
        {
            var sonuc = await _randevuServisi.OnaylaAsync(id, KullaniciId, AdminMi);
            MesajYaz(sonuc.Basarili, "Randevu onaylandı.", sonuc.Hata);
            return RedirectToAction(nameof(Details), new { id });
        }

        // ---------------- REDDET ----------------
        [HttpGet]
        public async Task<IActionResult> Reddet(int id)
        {
            var randevu = await YetkiliRandevular().AsNoTracking().FirstOrDefaultAsync(r => r.Id == id);
            return randevu == null ? NotFound() : View(randevu);
        }

        [HttpPost, ActionName("Reddet")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ReddetOnay(int id, string? redNedeni)
        {
            var sonuc = await _randevuServisi.ReddetAsync(id, KullaniciId, AdminMi, redNedeni);
            MesajYaz(sonuc.Basarili, "Randevu reddedildi; saat tekrar boşa çıktı.", sonuc.Hata);
            return RedirectToAction(nameof(Index));
        }

        // ---------------- TAMAMLA ----------------
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Tamamla(int id)
        {
            var sonuc = await _randevuServisi.TamamlaAsync(id, KullaniciId, AdminMi);
            MesajYaz(sonuc.Basarili, "Randevu tamamlandı. Şimdi muayene notunu girebilirsiniz.", sonuc.Hata);
            return sonuc.Basarili
                ? RedirectToAction(nameof(MuayeneNotu), new { id })
                : RedirectToAction(nameof(Details), new { id });
        }

        // ---------------- MUAYENE NOTU ----------------
        [HttpGet]
        public async Task<IActionResult> MuayeneNotu(int id)
        {
            var randevu = await YetkiliRandevular().AsNoTracking().FirstOrDefaultAsync(r => r.Id == id);
            if (randevu == null)
                return NotFound();

            if (randevu.Durum != RandevuDurumu.Tamamlandi)
            {
                TempData["Hata"] = "Muayene notu sadece tamamlanan randevulara girilebilir.";
                return RedirectToAction(nameof(Details), new { id });
            }

            ViewBag.Randevu = randevu;
            return View(new MuayeneNotuViewModel
            {
                Teshis = randevu.MuayeneNotu?.Teshis ?? string.Empty,
                Tedavi = randevu.MuayeneNotu?.Tedavi,
                Oneriler = randevu.MuayeneNotu?.Oneriler
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MuayeneNotu(int id, MuayeneNotuViewModel model)
        {
            if (ModelState.IsValid)
            {
                var sonuc = await _randevuServisi.MuayeneNotuKaydetAsync(
                    id, KullaniciId, AdminMi, model.Teshis, model.Tedavi, model.Oneriler);

                if (sonuc.Basarili)
                {
                    TempData["Basari"] = "Muayene notu kaydedildi.";
                    return RedirectToAction(nameof(Details), new { id });
                }
                ModelState.AddModelError(string.Empty, sonuc.Hata!);
            }

            var randevu = await YetkiliRandevular().AsNoTracking().FirstOrDefaultAsync(r => r.Id == id);
            if (randevu == null)
                return NotFound();

            ViewBag.Randevu = randevu;
            return View(model);
        }

        private void MesajYaz(bool basarili, string basariMesaji, string? hata)
        {
            if (basarili)
                TempData["Basari"] = basariMesaji;
            else
                TempData["Hata"] = hata;
        }
    }
}
