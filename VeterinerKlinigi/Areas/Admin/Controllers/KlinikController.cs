using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Areas.Admin.Models;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.Yardimcilar;

namespace VeterinerKlinigi.Areas.Admin.Controllers
{
    // Tek klinik üzerinden çalıştığımız için burada liste yok; klinik bilgileri ve
    // haftalık çalışma saatleri tek bir formda düzenlenir.
    [Area("Admin")]
    public class KlinikController : AdminControllerBase
    {
        private readonly ApplicationDbContext _db;

        public KlinikController(ApplicationDbContext db)
        {
            _db = db;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var klinik = await _db.Klinikler.AsNoTracking()
                .Include(k => k.CalismaSaatleri)
                .FirstOrDefaultAsync();
            if (klinik == null)
                return NotFound();

            var model = new KlinikViewModel
            {
                Id = klinik.Id,
                Ad = klinik.Ad,
                Adres = klinik.Adres,
                Telefon = klinik.Telefon,
                Eposta = klinik.Eposta,
                // Her gün için bir satır (kayıt yoksa varsayılan 09:00-18:00).
                CalismaSaatleri = GunUzantilari.HaftaninGunleri.Select(gun =>
                {
                    var kayit = klinik.CalismaSaatleri.FirstOrDefault(c => c.Gun == gun);
                    return new CalismaSaatiSatiri
                    {
                        Gun = gun,
                        AcilisSaati = kayit?.AcilisSaati ?? new TimeOnly(9, 0),
                        KapanisSaati = kayit?.KapanisSaati ?? new TimeOnly(18, 0),
                        KapaliMi = kayit?.KapaliMi ?? false
                    };
                }).ToList()
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(KlinikViewModel model)
        {
            // Özel kural: açık olan günlerde kapanış, açılıştan sonra olmalı.
            for (var i = 0; i < model.CalismaSaatleri.Count; i++)
            {
                var satir = model.CalismaSaatleri[i];
                if (!satir.KapaliMi && satir.AcilisSaati >= satir.KapanisSaati)
                    ModelState.AddModelError($"CalismaSaatleri[{i}].KapanisSaati",
                        "Kapanış saati açılış saatinden sonra olmalıdır.");
            }

            if (!ModelState.IsValid)
                return View(model);

            var klinik = await _db.Klinikler
                .Include(k => k.CalismaSaatleri)
                .FirstOrDefaultAsync(k => k.Id == model.Id);
            if (klinik == null)
                return NotFound();

            klinik.Ad = model.Ad.Trim();
            klinik.Adres = model.Adres.Trim();
            klinik.Telefon = model.Telefon.Trim();
            klinik.Eposta = string.IsNullOrWhiteSpace(model.Eposta) ? null : model.Eposta.Trim();

            foreach (var satir in model.CalismaSaatleri)
            {
                var kayit = klinik.CalismaSaatleri.FirstOrDefault(c => c.Gun == satir.Gun);
                if (kayit == null)
                {
                    kayit = new KlinikCalismaSaati { Gun = satir.Gun };
                    klinik.CalismaSaatleri.Add(kayit);
                }

                kayit.KapaliMi = satir.KapaliMi;
                kayit.AcilisSaati = satir.KapaliMi ? TimeOnly.MinValue : satir.AcilisSaati;
                kayit.KapanisSaati = satir.KapaliMi ? TimeOnly.MinValue : satir.KapanisSaati;
            }

            await _db.SaveChangesAsync();
            BasariMesaji("Klinik bilgileri ve çalışma saatleri kaydedildi.");
            return RedirectToAction(nameof(Index));
        }
    }
}
