using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Areas.Admin.Models;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.Yardimcilar;

namespace VeterinerKlinigi.Areas.Admin.Controllers
{
    // Veteriner CRUD. Her veteriner için Veteriner rolünde bir GİRİŞ HESABI da yönetilir;
    // böylece veteriner giriş yapıp kendi randevularını onaylayabilir (7. Gün).
    [Area("Admin")]
    public class VeterinerlerController : AdminControllerBase
    {
        private readonly ApplicationDbContext _db;
        private readonly UserManager<ApplicationUser> _kullaniciYoneticisi;

        public VeterinerlerController(ApplicationDbContext db, UserManager<ApplicationUser> kullaniciYoneticisi)
        {
            _db = db;
            _kullaniciYoneticisi = kullaniciYoneticisi;
        }

        // ---------------- LİSTE ----------------
        public async Task<IActionResult> Index()
        {
            var veterinerler = await _db.Veterinerler.AsNoTracking()
                .Include(v => v.Uzmanliklar)
                .Include(v => v.Hizmetler)
                .Include(v => v.Kullanici)
                .OrderBy(v => v.Ad).ThenBy(v => v.Soyad)
                .ToListAsync();
            return View(veterinerler);
        }

        // ---------------- DETAY ----------------
        public async Task<IActionResult> Details(int id)
        {
            var veteriner = await _db.Veterinerler.AsNoTracking()
                .Include(v => v.Uzmanliklar)
                .Include(v => v.Hizmetler)
                .Include(v => v.MusaitlikSaatleri)
                .Include(v => v.Kullanici)
                .FirstOrDefaultAsync(v => v.Id == id);
            if (veteriner == null)
                return NotFound();

            var simdi = DateTime.Now;
            ViewBag.YaklasanRandevuSayisi = await _db.Randevular.CountAsync(r =>
                r.VeterinerId == id && r.BaslangicZamani > simdi &&
                (r.Durum == RandevuDurumu.Bekliyor || r.Durum == RandevuDurumu.Onaylandi));

            return View(veteriner);
        }

        // ---------------- EKLE ----------------
        [HttpGet]
        public async Task<IActionResult> Create()
        {
            var model = new VeterinerFormViewModel { Unvan = "Vet. Hek.", Musaitlikler = BosMusaitlikler() };
            await SecenekleriDoldurAsync(model);
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(VeterinerFormViewModel model)
        {
            if (string.IsNullOrWhiteSpace(model.Sifre))
                ModelState.AddModelError(nameof(model.Sifre), "Yeni veteriner için şifre zorunludur.");

            if (!string.IsNullOrWhiteSpace(model.Eposta) && await _kullaniciYoneticisi.FindByEmailAsync(model.Eposta) != null)
                ModelState.AddModelError(nameof(model.Eposta), "Bu e-posta adresiyle zaten bir hesap var.");

            if (!ModelState.IsValid)
            {
                await SecenekleriDoldurAsync(model);
                return View(model);
            }

            // 1) Giriş hesabını oluştur ve Veteriner rolüne ekle
            var kullanici = new ApplicationUser
            {
                UserName = model.Eposta.Trim(),
                Email = model.Eposta.Trim(),
                EmailConfirmed = true,
                Ad = model.Ad.Trim(),
                Soyad = model.Soyad.Trim(),
                PhoneNumber = model.Telefon
            };

            var sonuc = await _kullaniciYoneticisi.CreateAsync(kullanici, model.Sifre!);
            if (!sonuc.Succeeded)
            {
                HatalariEkle(sonuc);
                await SecenekleriDoldurAsync(model);
                return View(model);
            }
            await _kullaniciYoneticisi.AddToRoleAsync(kullanici, Roller.Veteriner);

            // 2) Veteriner kaydını oluştur ve hesaba bağla
            var veteriner = new Veteriner
            {
                KlinikId = await _db.Klinikler.Select(k => k.Id).FirstAsync(),
                KullaniciId = kullanici.Id
            };
            await FormuAktarAsync(model, veteriner);

            _db.Veterinerler.Add(veteriner);
            await _db.SaveChangesAsync();

            BasariMesaji($"{veteriner.AdSoyad} eklendi. Giriş: {kullanici.Email}");
            return RedirectToAction(nameof(Index));
        }

        // ---------------- DÜZENLE ----------------
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var veteriner = await _db.Veterinerler.AsNoTracking()
                .Include(v => v.Uzmanliklar)
                .Include(v => v.Hizmetler)
                .Include(v => v.MusaitlikSaatleri)
                .Include(v => v.Kullanici)
                .FirstOrDefaultAsync(v => v.Id == id);
            if (veteriner == null)
                return NotFound();

            var model = new VeterinerFormViewModel
            {
                Id = veteriner.Id,
                Unvan = veteriner.Unvan,
                Ad = veteriner.Ad,
                Soyad = veteriner.Soyad,
                Telefon = veteriner.Telefon,
                Biyografi = veteriner.Biyografi,
                Eposta = veteriner.Kullanici?.Email ?? string.Empty,
                SecilenUzmanlikIdleri = veteriner.Uzmanliklar.Select(u => u.Id).ToList(),
                SecilenHizmetIdleri = veteriner.Hizmetler.Select(h => h.Id).ToList(),
                Musaitlikler = BosMusaitlikler()
            };

            // Kayıtlı müsaitlikleri ilgili gün satırlarına yerleştir.
            foreach (var satir in model.Musaitlikler)
            {
                var kayit = veteriner.MusaitlikSaatleri.FirstOrDefault(m => m.Gun == satir.Gun);
                if (kayit != null)
                {
                    satir.CalisiyorMu = true;
                    satir.BaslangicSaati = kayit.BaslangicSaati;
                    satir.BitisSaati = kayit.BitisSaati;
                }
            }

            await SecenekleriDoldurAsync(model);
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, VeterinerFormViewModel model)
        {
            if (id != model.Id)
                return NotFound();

            var veteriner = await _db.Veterinerler
                .Include(v => v.Uzmanliklar)
                .Include(v => v.Hizmetler)
                .Include(v => v.MusaitlikSaatleri)
                .Include(v => v.Kullanici)
                .FirstOrDefaultAsync(v => v.Id == id);
            if (veteriner == null)
                return NotFound();

            var ayniEpostali = string.IsNullOrWhiteSpace(model.Eposta) ? null : await _kullaniciYoneticisi.FindByEmailAsync(model.Eposta);
            if (ayniEpostali != null && ayniEpostali.Id != veteriner.KullaniciId)
                ModelState.AddModelError(nameof(model.Eposta), "Bu e-posta adresi başka bir hesap tarafından kullanılıyor.");

            if (veteriner.Kullanici == null && string.IsNullOrWhiteSpace(model.Sifre))
                ModelState.AddModelError(nameof(model.Sifre), "Bu veterinerin giriş hesabı yok; hesap oluşturmak için şifre giriniz.");

            if (!ModelState.IsValid)
            {
                await SecenekleriDoldurAsync(model);
                return View(model);
            }

            // ---- Giriş hesabı ----
            if (veteriner.Kullanici == null)
            {
                var yeniKullanici = new ApplicationUser
                {
                    UserName = model.Eposta.Trim(), Email = model.Eposta.Trim(), EmailConfirmed = true,
                    Ad = model.Ad.Trim(), Soyad = model.Soyad.Trim(), PhoneNumber = model.Telefon
                };
                var olusturma = await _kullaniciYoneticisi.CreateAsync(yeniKullanici, model.Sifre!);
                if (!olusturma.Succeeded)
                {
                    HatalariEkle(olusturma);
                    await SecenekleriDoldurAsync(model);
                    return View(model);
                }
                await _kullaniciYoneticisi.AddToRoleAsync(yeniKullanici, Roller.Veteriner);
                veteriner.KullaniciId = yeniKullanici.Id;
            }
            else
            {
                var kullanici = veteriner.Kullanici;
                kullanici.Ad = model.Ad.Trim();
                kullanici.Soyad = model.Soyad.Trim();
                kullanici.PhoneNumber = model.Telefon;

                if (!string.Equals(kullanici.Email, model.Eposta.Trim(), StringComparison.OrdinalIgnoreCase))
                {
                    await _kullaniciYoneticisi.SetEmailAsync(kullanici, model.Eposta.Trim());
                    await _kullaniciYoneticisi.SetUserNameAsync(kullanici, model.Eposta.Trim());
                }

                var guncelleme = await _kullaniciYoneticisi.UpdateAsync(kullanici);
                if (!guncelleme.Succeeded)
                {
                    HatalariEkle(guncelleme);
                    await SecenekleriDoldurAsync(model);
                    return View(model);
                }

                // Şifre alanı doluysa şifreyi değiştir (boşsa eski şifre kalır).
                if (!string.IsNullOrWhiteSpace(model.Sifre))
                {
                    var anahtar = await _kullaniciYoneticisi.GeneratePasswordResetTokenAsync(kullanici);
                    var sifreSonucu = await _kullaniciYoneticisi.ResetPasswordAsync(kullanici, anahtar, model.Sifre);
                    if (!sifreSonucu.Succeeded)
                    {
                        HatalariEkle(sifreSonucu);
                        await SecenekleriDoldurAsync(model);
                        return View(model);
                    }
                }
            }

            // ---- Veteriner bilgileri ----
            await FormuAktarAsync(model, veteriner);
            await _db.SaveChangesAsync();

            BasariMesaji($"{veteriner.AdSoyad} güncellendi.");
            return RedirectToAction(nameof(Index));
        }

        // ---------------- SİL ----------------
        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            var veteriner = await _db.Veterinerler.AsNoTracking()
                .Include(v => v.Kullanici)
                .FirstOrDefaultAsync(v => v.Id == id);
            if (veteriner == null)
                return NotFound();

            ViewBag.RandevuSayisi = await _db.Randevular.CountAsync(r => r.VeterinerId == id);
            return View(veteriner);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var veteriner = await _db.Veterinerler
                .Include(v => v.Kullanici)
                .FirstOrDefaultAsync(v => v.Id == id);
            if (veteriner == null)
                return NotFound();

            // İş kuralı: randevusu olan veteriner silinemez (geçmiş kayıtlar korunur).
            if (await _db.Randevular.AnyAsync(r => r.VeterinerId == id))
            {
                HataMesaji($"{veteriner.AdSoyad} adına randevular olduğu için silinemez.");
                return RedirectToAction(nameof(Index));
            }

            var kullanici = veteriner.Kullanici;
            var adSoyad = veteriner.AdSoyad;

            // Müsaitlik saatleri ve uzmanlık/hizmet bağlantıları veritabanında otomatik silinir (cascade).
            _db.Veterinerler.Remove(veteriner);
            await _db.SaveChangesAsync();

            // Veterinerin giriş hesabını da sil.
            if (kullanici != null)
                await _kullaniciYoneticisi.DeleteAsync(kullanici);

            BasariMesaji($"{adSoyad} ve giriş hesabı silindi.");
            return RedirectToAction(nameof(Index));
        }

        // ---------------- YARDIMCI METOTLAR ----------------

        // Formdaki bilgileri Veteriner nesnesine aktarır (hem ekle hem düzenle için ortak).
        private async Task FormuAktarAsync(VeterinerFormViewModel model, Veteriner veteriner)
        {
            veteriner.Unvan = string.IsNullOrWhiteSpace(model.Unvan) ? null : model.Unvan.Trim();
            veteriner.Ad = model.Ad.Trim();
            veteriner.Soyad = model.Soyad.Trim();
            veteriner.Telefon = model.Telefon;
            veteriner.Biyografi = model.Biyografi;

            // Çoka-çok: önce eski bağlantıları temizle, sonra seçilenleri ekle.
            var secilenUzmanliklar = await _db.Uzmanliklar
                .Where(u => model.SecilenUzmanlikIdleri.Contains(u.Id)).ToListAsync();
            veteriner.Uzmanliklar.Clear();
            foreach (var u in secilenUzmanliklar)
                veteriner.Uzmanliklar.Add(u);

            var secilenHizmetler = await _db.Hizmetler
                .Where(h => model.SecilenHizmetIdleri.Contains(h.Id)).ToListAsync();
            veteriner.Hizmetler.Clear();
            foreach (var h in secilenHizmetler)
                veteriner.Hizmetler.Add(h);

            // Müsaitlik: eski satırları sil, işaretlenen günler için yenilerini ekle.
            _db.MusaitlikSaatleri.RemoveRange(veteriner.MusaitlikSaatleri);
            veteriner.MusaitlikSaatleri.Clear();
            foreach (var satir in model.Musaitlikler.Where(m => m.CalisiyorMu))
            {
                veteriner.MusaitlikSaatleri.Add(new MusaitlikSaati
                {
                    Gun = satir.Gun,
                    BaslangicSaati = satir.BaslangicSaati,
                    BitisSaati = satir.BitisSaati
                });
            }
        }

        private async Task SecenekleriDoldurAsync(VeterinerFormViewModel model)
        {
            model.TumUzmanliklar = await _db.Uzmanliklar.AsNoTracking().OrderBy(u => u.Ad).ToListAsync();
            model.TumHizmetler = await _db.Hizmetler.AsNoTracking().OrderBy(h => h.Ad).ToListAsync();
        }

        private static List<MusaitlikSatiri> BosMusaitlikler() =>
            GunUzantilari.HaftaninGunleri.Select(gun => new MusaitlikSatiri
            {
                Gun = gun,
                CalisiyorMu = false,
                BaslangicSaati = new TimeOnly(9, 0),
                BitisSaati = new TimeOnly(17, 0)
            }).ToList();

        private void HatalariEkle(IdentityResult sonuc)
        {
            foreach (var hata in sonuc.Errors)
                ModelState.AddModelError(string.Empty, hata.Description);
        }
    }
}
