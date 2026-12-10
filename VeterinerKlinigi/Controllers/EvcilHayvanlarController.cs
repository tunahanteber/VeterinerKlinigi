using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Dtos;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.Models.ViewModels;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Controllers
{
    // Üyenin (hayvan sahibinin) kendi evcil hayvanları: Index, Details, Create, Edit, Delete
    //
    // YETKİ KURALI: Bu controller'daki HER sorgu BenimHayvanlarim() ile başlar, yani sadece
    // giriş yapan üyenin hayvanlarını görür. Adres çubuğunda /EvcilHayvanlar/Details/5 yazıp
    // başkasının hayvanının id'sini denese bile kayıt "bulunamadı" (404) döner.
    [Authorize(Roles = Roller.Uye)]
    public class EvcilHayvanlarController : Controller
    {
        private static readonly string[] IzinliUzantilar = { ".jpg", ".jpeg", ".png", ".webp" };
        private const long MaksimumFotografBoyutu = 2 * 1024 * 1024; // 2 MB

        private readonly ApplicationDbContext _db;
        private readonly UserManager<ApplicationUser> _kullaniciYoneticisi;
        private readonly IAsiService _asiServisi;
        private readonly IWebHostEnvironment _ortam;

        public EvcilHayvanlarController(ApplicationDbContext db, UserManager<ApplicationUser> kullaniciYoneticisi,
                                        IAsiService asiServisi, IWebHostEnvironment ortam)
        {
            _db = db;
            _kullaniciYoneticisi = kullaniciYoneticisi;
            _asiServisi = asiServisi;
            _ortam = ortam;
        }

        private string KullaniciId => _kullaniciYoneticisi.GetUserId(User)!;

        // Sadece giriş yapan üyenin hayvanları.
        private IQueryable<EvcilHayvan> BenimHayvanlarim()
        {
            var kullaniciId = KullaniciId;
            return _db.EvcilHayvanlar.Where(e => e.SahipId == kullaniciId);
        }

        // ---------------- LİSTE ----------------
        public async Task<IActionResult> Index()
        {
            var hayvanlar = await BenimHayvanlarim().AsNoTracking().OrderBy(e => e.Ad).ToListAsync();

            // Her hayvanın sıradaki aşısı (aşı kuralları AsiService'te, tek yerde).
            var siradakiAsilar = new Dictionary<int, AsiKaydiDto?>();
            foreach (var hayvan in hayvanlar)
                siradakiAsilar[hayvan.Id] = (await _asiServisi.AsiTakvimiGetirAsync(hayvan.Id, KullaniciId))?.SiradakiAsi;

            ViewBag.SiradakiAsilar = siradakiAsilar;
            return View(hayvanlar);
        }

        // ---------------- DETAY ----------------
        public async Task<IActionResult> Details(int id)
        {
            var hayvan = await BenimHayvanlarim().AsNoTracking().FirstOrDefaultAsync(e => e.Id == id);
            if (hayvan == null)
                return NotFound(); // başkasının hayvanı da olsa, hiç olmasa da aynı cevap

            ViewBag.AsiTakvimi = await _asiServisi.AsiTakvimiGetirAsync(id, KullaniciId);

            // Hayvanın randevu geçmişi ve muayene notları
            ViewBag.Randevular = await _db.Randevular.AsNoTracking()
                .Include(r => r.Hizmet)
                .Include(r => r.Veteriner)
                .Include(r => r.MuayeneNotu)
                .Where(r => r.EvcilHayvanId == id)
                .OrderByDescending(r => r.BaslangicZamani)
                .ToListAsync();

            return View(hayvan);
        }

        // ---------------- EKLE ----------------
        [HttpGet]
        public IActionResult Create()
        {
            return View(new EvcilHayvanFormViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(EvcilHayvanFormViewModel model)
        {
            EkKontroller(model);
            if (!ModelState.IsValid)
                return View(model);

            // SahipId formdan DEĞİL, oturumdan alınır.
            var hayvan = new EvcilHayvan { SahipId = KullaniciId };
            FormuAktar(model, hayvan);

            if (model.Fotograf != null)
                hayvan.FotografYolu = await FotografKaydetAsync(model.Fotograf);

            _db.EvcilHayvanlar.Add(hayvan);
            await _db.SaveChangesAsync();

            TempData["Basari"] = $"{hayvan.Ad} eklendi.";
            return RedirectToAction(nameof(Details), new { id = hayvan.Id });
        }

        // ---------------- DÜZENLE ----------------
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var hayvan = await BenimHayvanlarim().AsNoTracking().FirstOrDefaultAsync(e => e.Id == id);
            if (hayvan == null)
                return NotFound();

            return View(new EvcilHayvanFormViewModel
            {
                Id = hayvan.Id,
                Ad = hayvan.Ad,
                Tur = hayvan.Tur,
                Irk = hayvan.Irk,
                DogumTarihi = hayvan.DogumTarihi,
                Kilo = hayvan.Kilo,
                MevcutFotografYolu = hayvan.FotografYolu
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, EvcilHayvanFormViewModel model)
        {
            if (id != model.Id)
                return NotFound();

            var hayvan = await BenimHayvanlarim().FirstOrDefaultAsync(e => e.Id == id);
            if (hayvan == null)
                return NotFound();

            EkKontroller(model);
            if (!ModelState.IsValid)
            {
                model.MevcutFotografYolu = hayvan.FotografYolu; // formdan gelen değere güvenmiyoruz
                return View(model);
            }

            FormuAktar(model, hayvan);

            // Yeni fotoğraf yüklendiyse veya "kaldır" işaretlendiyse eski dosyayı sil.
            if (model.Fotograf != null || model.FotografiKaldir)
            {
                FotografSil(hayvan.FotografYolu);
                hayvan.FotografYolu = model.Fotograf != null ? await FotografKaydetAsync(model.Fotograf) : null;
            }

            await _db.SaveChangesAsync();

            TempData["Basari"] = $"{hayvan.Ad} güncellendi.";
            return RedirectToAction(nameof(Details), new { id = hayvan.Id });
        }

        // ---------------- SİL ----------------
        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            var hayvan = await BenimHayvanlarim().AsNoTracking().FirstOrDefaultAsync(e => e.Id == id);
            if (hayvan == null)
                return NotFound();

            ViewBag.AktifRandevuSayisi = await AktifRandevuSayisiAsync(id);
            return View(hayvan);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var hayvan = await BenimHayvanlarim().FirstOrDefaultAsync(e => e.Id == id);
            if (hayvan == null)
                return NotFound();

            // İş kuralı: yaklaşan (bekleyen/onaylı) randevusu olan hayvan silinemez.
            if (await AktifRandevuSayisiAsync(id) > 0)
            {
                TempData["Hata"] = $"{hayvan.Ad} için yaklaşan randevular var. Önce randevuları iptal etmelisiniz.";
                return RedirectToAction(nameof(Details), new { id });
            }

            FotografSil(hayvan.FotografYolu);
            _db.EvcilHayvanlar.Remove(hayvan); // aşı kayıtları ve geçmiş randevular da silinir (cascade)
            await _db.SaveChangesAsync();

            TempData["Basari"] = $"{hayvan.Ad} silindi.";
            return RedirectToAction(nameof(Index));
        }

        // ---------------- YARDIMCI METOTLAR ----------------

        private Task<int> AktifRandevuSayisiAsync(int evcilHayvanId)
        {
            var simdi = DateTime.Now;
            return _db.Randevular.CountAsync(r => r.EvcilHayvanId == evcilHayvanId
                && r.BaslangicZamani > simdi
                && (r.Durum == RandevuDurumu.Bekliyor || r.Durum == RandevuDurumu.Onaylandi));
        }

        // Veri anotasyonlarıyla ifade edilemeyen ek sunucu tarafı kontroller.
        private void EkKontroller(EvcilHayvanFormViewModel model)
        {
            var bugun = DateOnly.FromDateTime(DateTime.Today);
            if (model.DogumTarihi > bugun)
                ModelState.AddModelError(nameof(model.DogumTarihi), "Doğum tarihi bugünden ileri olamaz.");
            else if (model.DogumTarihi < bugun.AddYears(-80))
                ModelState.AddModelError(nameof(model.DogumTarihi), "Doğum tarihi 80 yıldan eski olamaz.");

            if (model.Fotograf != null)
            {
                var uzanti = Path.GetExtension(model.Fotograf.FileName).ToLowerInvariant();
                if (!IzinliUzantilar.Contains(uzanti) || !model.Fotograf.ContentType.StartsWith("image/"))
                    ModelState.AddModelError(nameof(model.Fotograf), "Sadece JPG, PNG veya WEBP fotoğraf yükleyebilirsiniz.");
                else if (model.Fotograf.Length == 0)
                    ModelState.AddModelError(nameof(model.Fotograf), "Seçilen dosya boş.");
                else if (model.Fotograf.Length > MaksimumFotografBoyutu)
                    ModelState.AddModelError(nameof(model.Fotograf), "Fotoğraf en fazla 2 MB olabilir.");
            }
        }

        private static void FormuAktar(EvcilHayvanFormViewModel model, EvcilHayvan hayvan)
        {
            hayvan.Ad = model.Ad.Trim();
            hayvan.Tur = model.Tur!.Value;
            hayvan.Irk = string.IsNullOrWhiteSpace(model.Irk) ? null : model.Irk.Trim();
            hayvan.DogumTarihi = model.DogumTarihi!.Value;
            hayvan.Kilo = model.Kilo!.Value;
        }

        // Fotoğrafı wwwroot/uploads/hayvanlar altına RASTGELE bir adla kaydeder
        // (kullanıcının verdiği dosya adını kullanmıyoruz; güvenlik ve çakışma için).
        private async Task<string> FotografKaydetAsync(IFormFile dosya)
        {
            var uzanti = Path.GetExtension(dosya.FileName).ToLowerInvariant();
            var klasor = Path.Combine(_ortam.WebRootPath, "uploads", "hayvanlar");
            Directory.CreateDirectory(klasor);

            var dosyaAdi = $"{Guid.NewGuid():N}{uzanti}";
            await using (var akis = System.IO.File.Create(Path.Combine(klasor, dosyaAdi)))
            {
                await dosya.CopyToAsync(akis);
            }

            return $"/uploads/hayvanlar/{dosyaAdi}";
        }

        private void FotografSil(string? yol)
        {
            if (string.IsNullOrEmpty(yol) || !yol.StartsWith("/uploads/hayvanlar/"))
                return;

            var tamYol = Path.Combine(_ortam.WebRootPath, yol.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
            if (System.IO.File.Exists(tamYol))
                System.IO.File.Delete(tamYol);
        }
    }
}
