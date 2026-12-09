using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Controllers
{
    // Aşı kaydı ekle / düzenle / sil. Liste, hayvanın detay sayfasında (aşı takvimi) gösterilir.
    // YETKİ: Her işlemde aşının ait olduğu hayvanın sahibi giriş yapan üye mi diye bakılır.
    [Authorize(Roles = Roller.Uye)]
    public class AsiKayitlariController : Controller
    {
        private readonly ApplicationDbContext _db;
        private readonly UserManager<ApplicationUser> _kullaniciYoneticisi;

        public AsiKayitlariController(ApplicationDbContext db, UserManager<ApplicationUser> kullaniciYoneticisi)
        {
            _db = db;
            _kullaniciYoneticisi = kullaniciYoneticisi;
        }

        private string KullaniciId => _kullaniciYoneticisi.GetUserId(User)!;

        // Giriş yapan üyenin hayvanına ait aşı kaydını getirir; değilse null.
        private Task<AsiKaydi?> BenimAsiKaydimAsync(int id)
        {
            var kullaniciId = KullaniciId;
            return _db.AsiKayitlari
                .Include(a => a.EvcilHayvan)
                .FirstOrDefaultAsync(a => a.Id == id && a.EvcilHayvan!.SahipId == kullaniciId);
        }

        private Task<EvcilHayvan?> BenimHayvanimAsync(int evcilHayvanId)
        {
            var kullaniciId = KullaniciId;
            return _db.EvcilHayvanlar.AsNoTracking()
                .FirstOrDefaultAsync(e => e.Id == evcilHayvanId && e.SahipId == kullaniciId);
        }

        // ---------------- EKLE ----------------
        // GET /AsiKayitlari/Create?evcilHayvanId=1
        [HttpGet]
        public async Task<IActionResult> Create(int evcilHayvanId)
        {
            var hayvan = await BenimHayvanimAsync(evcilHayvanId);
            if (hayvan == null)
                return NotFound();

            ViewBag.HayvanAdi = hayvan.Ad;
            return View(new AsiKaydi
            {
                EvcilHayvanId = hayvan.Id,
                YapilmaTarihi = DateOnly.FromDateTime(DateTime.Today)
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("EvcilHayvanId,AsiAdi,YapilmaTarihi,SonrakiDozTarihi,Notlar")] AsiKaydi asi)
        {
            // Formdaki EvcilHayvanId değiştirilip başkasının hayvanına aşı eklenmeye çalışılırsa engellenir.
            var hayvan = await BenimHayvanimAsync(asi.EvcilHayvanId);
            if (hayvan == null)
                return NotFound();

            TarihKontrolu(asi);
            if (!ModelState.IsValid)
            {
                ViewBag.HayvanAdi = hayvan.Ad;
                return View(asi);
            }

            asi.AsiAdi = asi.AsiAdi.Trim();
            _db.AsiKayitlari.Add(asi);
            await _db.SaveChangesAsync();

            TempData["Basari"] = $"{hayvan.Ad} için '{asi.AsiAdi}' kaydedildi.";
            return RedirectToAction("Details", "EvcilHayvanlar", new { id = hayvan.Id });
        }

        // ---------------- DÜZENLE ----------------
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var asi = await BenimAsiKaydimAsync(id);
            if (asi == null)
                return NotFound();

            ViewBag.HayvanAdi = asi.EvcilHayvan!.Ad;
            return View(asi);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,AsiAdi,YapilmaTarihi,SonrakiDozTarihi,Notlar")] AsiKaydi form)
        {
            if (id != form.Id)
                return NotFound();

            var asi = await BenimAsiKaydimAsync(id);
            if (asi == null)
                return NotFound();

            TarihKontrolu(form);
            if (!ModelState.IsValid)
            {
                ViewBag.HayvanAdi = asi.EvcilHayvan!.Ad;
                form.EvcilHayvanId = asi.EvcilHayvanId;
                return View(form);
            }

            asi.AsiAdi = form.AsiAdi.Trim();
            asi.YapilmaTarihi = form.YapilmaTarihi;
            asi.SonrakiDozTarihi = form.SonrakiDozTarihi;
            asi.Notlar = form.Notlar;
            await _db.SaveChangesAsync();

            TempData["Basari"] = $"'{asi.AsiAdi}' güncellendi.";
            return RedirectToAction("Details", "EvcilHayvanlar", new { id = asi.EvcilHayvanId });
        }

        // ---------------- SİL ----------------
        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            var asi = await BenimAsiKaydimAsync(id);
            return asi == null ? NotFound() : View(asi);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var asi = await BenimAsiKaydimAsync(id);
            if (asi == null)
                return NotFound();

            var hayvanId = asi.EvcilHayvanId;
            _db.AsiKayitlari.Remove(asi);
            await _db.SaveChangesAsync();

            TempData["Basari"] = $"'{asi.AsiAdi}' kaydı silindi.";
            return RedirectToAction("Details", "EvcilHayvanlar", new { id = hayvanId });
        }

        // Sunucu tarafı tarih kuralları
        private void TarihKontrolu(AsiKaydi asi)
        {
            var bugun = DateOnly.FromDateTime(DateTime.Today);

            if (asi.YapilmaTarihi > bugun)
                ModelState.AddModelError(nameof(AsiKaydi.YapilmaTarihi), "Aşının yapıldığı tarih bugünden ileri olamaz.");

            if (asi.SonrakiDozTarihi.HasValue && asi.SonrakiDozTarihi <= asi.YapilmaTarihi)
                ModelState.AddModelError(nameof(AsiKaydi.SonrakiDozTarihi), "Sonraki doz tarihi, aşının yapıldığı tarihten sonra olmalıdır.");
        }
    }
}
