using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Areas.Admin.Controllers
{
    // Uzmanlık alanları CRUD (Küçük Hayvan, Egzotik Hayvan, Cerrahi, Dermatoloji ...)
    [Area("Admin")]
    public class UzmanliklarController : AdminControllerBase
    {
        private readonly ApplicationDbContext _db;

        public UzmanliklarController(ApplicationDbContext db)
        {
            _db = db;
        }

        public async Task<IActionResult> Index()
        {
            var uzmanliklar = await _db.Uzmanliklar.AsNoTracking()
                .Include(u => u.Veterinerler)
                .OrderBy(u => u.Ad)
                .ToListAsync();
            return View(uzmanliklar);
        }

        [HttpGet]
        public IActionResult Create() => View(new Uzmanlik());

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Ad")] Uzmanlik uzmanlik)
        {
            if (!string.IsNullOrWhiteSpace(uzmanlik.Ad) && await _db.Uzmanliklar.AnyAsync(u => u.Ad == uzmanlik.Ad.Trim()))
                ModelState.AddModelError(nameof(Uzmanlik.Ad), "Bu uzmanlık alanı zaten var.");

            if (!ModelState.IsValid)
                return View(uzmanlik);

            uzmanlik.Ad = uzmanlik.Ad.Trim();
            _db.Uzmanliklar.Add(uzmanlik);
            await _db.SaveChangesAsync();

            BasariMesaji($"'{uzmanlik.Ad}' eklendi.");
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var uzmanlik = await _db.Uzmanliklar.FindAsync(id);
            return uzmanlik == null ? NotFound() : View(uzmanlik);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,Ad")] Uzmanlik form)
        {
            if (id != form.Id)
                return NotFound();

            if (!string.IsNullOrWhiteSpace(form.Ad) && await _db.Uzmanliklar.AnyAsync(u => u.Ad == form.Ad.Trim() && u.Id != id))
                ModelState.AddModelError(nameof(Uzmanlik.Ad), "Bu uzmanlık alanı zaten var.");

            if (!ModelState.IsValid)
                return View(form);

            var uzmanlik = await _db.Uzmanliklar.FindAsync(id);
            if (uzmanlik == null)
                return NotFound();

            uzmanlik.Ad = form.Ad.Trim();
            await _db.SaveChangesAsync();

            BasariMesaji($"'{uzmanlik.Ad}' güncellendi.");
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            var uzmanlik = await _db.Uzmanliklar.AsNoTracking()
                .Include(u => u.Veterinerler)
                .FirstOrDefaultAsync(u => u.Id == id);
            return uzmanlik == null ? NotFound() : View(uzmanlik);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var uzmanlik = await _db.Uzmanliklar.FindAsync(id);
            if (uzmanlik == null)
                return NotFound();

            // Veterinerlerle olan bağlantılar (ara tablo satırları) otomatik silinir; veterinerler silinmez.
            _db.Uzmanliklar.Remove(uzmanlik);
            await _db.SaveChangesAsync();

            BasariMesaji($"'{uzmanlik.Ad}' silindi.");
            return RedirectToAction(nameof(Index));
        }
    }
}
