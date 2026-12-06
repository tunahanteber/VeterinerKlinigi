using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.Models.ViewModels;

namespace VeterinerKlinigi.Controllers
{
    // Giriş, kayıt ve çıkış işlemleri. Adres örnekleri: /Hesap/Giris, /Hesap/Kayit
    public class HesapController : Controller
    {
        private readonly SignInManager<ApplicationUser> _girisYoneticisi;
        private readonly UserManager<ApplicationUser> _kullaniciYoneticisi;

        // Dependency Injection: bu servisleri Program.cs'te kaydettik, ASP.NET Core otomatik veriyor.
        public HesapController(SignInManager<ApplicationUser> girisYoneticisi,
                               UserManager<ApplicationUser> kullaniciYoneticisi)
        {
            _girisYoneticisi = girisYoneticisi;
            _kullaniciYoneticisi = kullaniciYoneticisi;
        }

        // ---------------- GİRİŞ ----------------
        [HttpGet]
        [AllowAnonymous]
        public IActionResult Giris(string? returnUrl = null)
        {
            if (User.Identity?.IsAuthenticated == true)
                return RedirectToAction("Index", "Home");

            ViewData["ReturnUrl"] = returnUrl;
            return View();
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken] // CSRF saldırılarına karşı koruma
        public async Task<IActionResult> Giris(GirisViewModel model, string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;

            // Sunucu tarafı doğrulama: tarayıcıda JavaScript kapalı olsa bile kontrol edilir.
            if (!ModelState.IsValid)
                return View(model);

            // Kullanıcı adı olarak e-posta kullanıyoruz.
            // lockoutOnFailure: true -> 5 hatalı denemede hesap 5 dakika kilitlenir.
            var sonuc = await _girisYoneticisi.PasswordSignInAsync(
                model.Eposta, model.Sifre, model.BeniHatirla, lockoutOnFailure: true);

            if (sonuc.Succeeded)
            {
                // Sadece kendi sitemizin içindeki adreslere yönlendir (açık yönlendirme açığını önler).
                if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                    return LocalRedirect(returnUrl);

                return RedirectToAction("Index", "Home");
            }

            if (sonuc.IsLockedOut)
                ModelState.AddModelError(string.Empty, "Çok fazla hatalı deneme yaptınız. Lütfen 5 dakika sonra tekrar deneyin.");
            else
                ModelState.AddModelError(string.Empty, "E-posta veya şifre hatalı.");

            return View(model);
        }

        // ---------------- KAYIT ----------------
        [HttpGet]
        [AllowAnonymous]
        public IActionResult Kayit()
        {
            if (User.Identity?.IsAuthenticated == true)
                return RedirectToAction("Index", "Home");

            return View();
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Kayit(KayitViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var kullanici = new ApplicationUser
            {
                UserName = model.Eposta,
                Email = model.Eposta,
                Ad = model.Ad.Trim(),
                Soyad = model.Soyad.Trim(),
                PhoneNumber = model.Telefon
            };

            var sonuc = await _kullaniciYoneticisi.CreateAsync(kullanici, model.Sifre);

            if (sonuc.Succeeded)
            {
                // Siteden kayıt olan herkes "Üye" (hayvan sahibi) rolünü alır.
                // Admin ve Veteriner hesaplarını sadece Admin oluşturabilir.
                await _kullaniciYoneticisi.AddToRoleAsync(kullanici, Roller.Uye);
                await _girisYoneticisi.SignInAsync(kullanici, isPersistent: false);

                TempData["Basari"] = $"Hoş geldiniz {kullanici.AdSoyad}! Kaydınız oluşturuldu.";
                return RedirectToAction("Index", "Home");
            }

            // Identity hatalarını (ör. e-posta zaten kayıtlı) forma ekle.
            foreach (var hata in sonuc.Errors)
                ModelState.AddModelError(string.Empty, hata.Description);

            return View(model);
        }

        // ---------------- ÇIKIŞ ----------------
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cikis()
        {
            await _girisYoneticisi.SignOutAsync();
            return RedirectToAction("Index", "Home");
        }

        // Yetkisi olmayan sayfaya girmeye çalışan kullanıcı buraya yönlendirilir.
        [HttpGet]
        [AllowAnonymous]
        public IActionResult ErisimEngellendi()
        {
            return View();
        }
    }
}
