using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Areas.Admin.Controllers
{
    // Hizmet CRUD: Index (liste), Details, Create, Edit, Delete
    [Area("Admin")]
    public class HizmetlerController : AdminControllerBase
    {
        private readonly ApplicationDbContext _db;

        public HizmetlerController(ApplicationDbContext db)
        {
            _db = db;
        }

        // ---------------- LİSTE ----------------
        public async Task<IActionResult> Index()
        {
            var hizmetler = await _db.Hizmetler.AsNoTracking()
                .Include(h => h.Veterinerler)
                .OrderBy(h => h.Ad)
                .ToListAsync();

            // LINQ GroupBy: her hizmetin kaç randevusu var?
            ViewBag.RandevuSayilari = await _db.Randevular
                .GroupBy(r => r.HizmetId)
                .Select(g => new { HizmetId = g.Key, Sayi = g.Count() })
                .ToDictionaryAsync(x => x.HizmetId, x => x.Sayi);

            return View(hizmetler);
        }

        // ---------------- DETAY ----------------
        public async Task<IActionResult> Details(int id)
        {
            var hizmet = await _db.Hizmetler.AsNoTracking()
                .Include(h => h.Veterinerler)
                .FirstOrDefaultAsync(h => h.Id == id);
            if (hizmet == null)
                return NotFound();

            ViewBag.RandevuSayisi = await _db.Randevular.CountAsync(r => r.HizmetId == id);
            return View(hizmet);
        }

        // ---------------- EKLE ----------------
        [HttpGet]
        public IActionResult Create()
        {
            return View(new Hizmet { AktifMi = true, SureDakika = 30 });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        // [Bind]: sadece formdaki bu alanlar modele aktarılır (fazladan alan gönderilmesini engeller).
        public async Task<IActionResult> Create([Bind("Ad,Aciklama,SureDakika,Ucret,AktifMi")] Hizmet hizmet)
        {
            if (!string.IsNullOrWhiteSpace(hizmet.Ad) && await _db.Hizmetler.AnyAsync(h => h.Ad == hizmet.Ad.Trim()))
                ModelState.AddModelError(nameof(Hizmet.Ad), "Bu adla bir hizmet zaten var.");

            if (!ModelState.IsValid)
                return View(hizmet);

            hizmet.Ad = hizmet.Ad.Trim();
            hizmet.KlinikId = await _db.Klinikler.Select(k => k.Id).FirstAsync();

            _db.Hizmetler.Add(hizmet);
            await _db.SaveChangesAsync();

            BasariMesaji($"'{hizmet.Ad}' hizmeti eklendi.");
            return RedirectToAction(nameof(Index));
        }

        // ---------------- DÜZENLE ----------------
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var hizmet = await _db.Hizmetler.FindAsync(id);
            if (hizmet == null)
                return NotFound();

            return View(hizmet);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,Ad,Aciklama,SureDakika,Ucret,AktifMi")] Hizmet form)
        {
            if (id != form.Id)
                return NotFound();

            if (!string.IsNullOrWhiteSpace(form.Ad) && await _db.Hizmetler.AnyAsync(h => h.Ad == form.Ad.Trim() && h.Id != id))
                ModelState.AddModelError(nameof(Hizmet.Ad), "Bu adla bir hizmet zaten var.");

            if (!ModelState.IsValid)
                return View(form);

            var hizmet = await _db.Hizmetler.FindAsync(id);
            if (hizmet == null)
                return NotFound();

            // Sadece düzenlenebilir alanları güncelliyoruz.
            // Not: Mevcut randevuların süre ve ücreti değişmez (randevu oluşurken kopyalanmıştı).
            hizmet.Ad = form.Ad.Trim();
            hizmet.Aciklama = form.Aciklama;
            hizmet.SureDakika = form.SureDakika;
            hizmet.Ucret = form.Ucret;
            hizmet.AktifMi = form.AktifMi;

            await _db.SaveChangesAsync();

            BasariMesaji($"'{hizmet.Ad}' hizmeti güncellendi.");
            return RedirectToAction(nameof(Index));
        }

        // ---------------- SİL ----------------
        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            var hizmet = await _db.Hizmetler.AsNoTracking().FirstOrDefaultAsync(h => h.Id == id);
            if (hizmet == null)
                return NotFound();

            ViewBag.RandevuSayisi = await _db.Randevular.CountAsync(r => r.HizmetId == id);
            return View(hizmet);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var hizmet = await _db.Hizmetler.FindAsync(id);
            if (hizmet == null)
                return NotFound();

            // İş kuralı: randevusu olan hizmet silinemez (geçmiş kayıtlar ve ciro raporu bozulmasın).
            if (await _db.Randevular.AnyAsync(r => r.HizmetId == id))
            {
                HataMesaji($"'{hizmet.Ad}' hizmetine ait randevular olduğu için silinemez. Bunun yerine hizmeti pasif yapabilirsiniz.");
                return RedirectToAction(nameof(Index));
            }

            _db.Hizmetler.Remove(hizmet);
            await _db.SaveChangesAsync();

            BasariMesaji($"'{hizmet.Ad}' hizmeti silindi.");
            return RedirectToAction(nameof(Index));
        }
    }
}
