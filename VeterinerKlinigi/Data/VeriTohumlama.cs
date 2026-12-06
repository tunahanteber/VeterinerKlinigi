using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Data
{
    // Uygulama her açıldığında çalışır:
    //  1) Bekleyen migration varsa veritabanına uygular,
    //  2) Rolleri (Admin, Veteriner, Uye) oluşturur,
    //  3) Admin hesabını, örnek veterinerleri ve örnek bir üyeyi ekler.
    // Kayıt zaten varsa tekrar eklemez; yani defalarca çalışması sorun değildir.
    public static class VeriTohumlama
    {
        public static async Task CalistirAsync(IServiceProvider servisler)
        {
            var db = servisler.GetRequiredService<ApplicationDbContext>();
            var kullaniciYoneticisi = servisler.GetRequiredService<UserManager<ApplicationUser>>();
            var rolYoneticisi = servisler.GetRequiredService<RoleManager<IdentityRole>>();

            await db.Database.MigrateAsync();

            // ---- 1) Roller ----
            foreach (var rol in Roller.Tumu)
            {
                if (!await rolYoneticisi.RoleExistsAsync(rol))
                    await rolYoneticisi.CreateAsync(new IdentityRole(rol));
            }

            // ---- 2) Admin (ödevde istenen hesap) ----
            await KullaniciOlusturAsync(kullaniciYoneticisi,
                "b241210026@sakarya.edu.tr", "sau", "Tunahan", "Teber", Roller.Admin);

            // ---- 3) Örnek veterinerler ----
            if (!await db.Veterinerler.AnyAsync())
            {
                await VeterinerEkleAsync(db, kullaniciYoneticisi,
                    eposta: "ayse.yilmaz@patidostu.com", unvan: "Vet. Hek.", ad: "Ayşe", soyad: "Yılmaz",
                    uzmanlikIdleri: new[] { 1, 4 },          // Küçük Hayvan, Dermatoloji
                    hizmetIdleri: new[] { 1, 2, 5 },          // Muayene, Aşı, Tıraş-Bakım
                    musaitlikler: new[]
                    {
                        (DayOfWeek.Monday, 9, 17), (DayOfWeek.Tuesday, 9, 17), (DayOfWeek.Wednesday, 9, 17),
                        (DayOfWeek.Thursday, 9, 17), (DayOfWeek.Friday, 9, 17)
                    });

                await VeterinerEkleAsync(db, kullaniciYoneticisi,
                    eposta: "mehmet.kaya@patidostu.com", unvan: "Op. Dr.", ad: "Mehmet", soyad: "Kaya",
                    uzmanlikIdleri: new[] { 1, 3 },          // Küçük Hayvan, Cerrahi
                    hizmetIdleri: new[] { 1, 3, 4 },          // Muayene, Kısırlaştırma, Diş Temizliği
                    musaitlikler: new[]
                    {
                        (DayOfWeek.Monday, 9, 18), (DayOfWeek.Wednesday, 9, 18),
                        (DayOfWeek.Friday, 9, 18), (DayOfWeek.Saturday, 10, 16)
                    });

                await VeterinerEkleAsync(db, kullaniciYoneticisi,
                    eposta: "zeynep.demir@patidostu.com", unvan: "Vet. Hek.", ad: "Zeynep", soyad: "Demir",
                    uzmanlikIdleri: new[] { 2, 5 },          // Egzotik Hayvan, İç Hastalıkları
                    hizmetIdleri: new[] { 1, 2 },             // Muayene, Aşı
                    musaitlikler: new[]
                    {
                        (DayOfWeek.Tuesday, 10, 18), (DayOfWeek.Thursday, 10, 18), (DayOfWeek.Saturday, 10, 16)
                    });
            }

            // ---- 4) Örnek üye (hayvan sahibi) + evcil hayvanları ----
            var uye = await KullaniciOlusturAsync(kullaniciYoneticisi,
                "uye@test.com", "123", "Ali", "Demir", Roller.Uye);

            if (!await db.EvcilHayvanlar.AnyAsync(e => e.SahipId == uye.Id))
            {
                var pamuk = new EvcilHayvan
                {
                    Ad = "Pamuk", Tur = HayvanTuru.Kedi, Irk = "Van Kedisi",
                    DogumTarihi = new DateOnly(2023, 4, 15), Kilo = 4.2m, SahipId = uye.Id
                };
                pamuk.AsiKayitlari.Add(new AsiKaydi { AsiAdi = "Karma Aşı", YapilmaTarihi = new DateOnly(2026, 6, 10), SonrakiDozTarihi = new DateOnly(2027, 6, 10) });
                pamuk.AsiKayitlari.Add(new AsiKaydi { AsiAdi = "Kuduz Aşısı", YapilmaTarihi = new DateOnly(2026, 3, 1), SonrakiDozTarihi = new DateOnly(2027, 3, 1) });
                pamuk.AsiKayitlari.Add(new AsiKaydi { AsiAdi = "İç Parazit", YapilmaTarihi = new DateOnly(2026, 10, 20), SonrakiDozTarihi = new DateOnly(2026, 12, 20) });

                var karabas = new EvcilHayvan
                {
                    Ad = "Karabaş", Tur = HayvanTuru.Kopek, Irk = "Kangal",
                    DogumTarihi = new DateOnly(2021, 9, 1), Kilo = 48.5m, SahipId = uye.Id
                };
                karabas.AsiKayitlari.Add(new AsiKaydi { AsiAdi = "Kuduz Aşısı", YapilmaTarihi = new DateOnly(2026, 9, 5), SonrakiDozTarihi = new DateOnly(2027, 9, 5) });

                db.EvcilHayvanlar.AddRange(pamuk, karabas);
                await db.SaveChangesAsync();
            }
        }

        // Kullanıcı yoksa oluşturur, verilen role ekler ve kullanıcıyı döndürür.
        private static async Task<ApplicationUser> KullaniciOlusturAsync(
            UserManager<ApplicationUser> yonetici, string eposta, string sifre, string ad, string soyad, string rol)
        {
            var kullanici = await yonetici.FindByEmailAsync(eposta);
            if (kullanici == null)
            {
                kullanici = new ApplicationUser
                {
                    UserName = eposta, Email = eposta, EmailConfirmed = true, Ad = ad, Soyad = soyad
                };
                var sonuc = await yonetici.CreateAsync(kullanici, sifre);
                if (!sonuc.Succeeded)
                    throw new InvalidOperationException(
                        $"{eposta} oluşturulamadı: " + string.Join(", ", sonuc.Errors.Select(e => e.Description)));
            }

            if (!await yonetici.IsInRoleAsync(kullanici, rol))
                await yonetici.AddToRoleAsync(kullanici, rol);

            return kullanici;
        }

        // Veteriner rolünde bir kullanıcı hesabı + ona bağlı Veteriner kaydı oluşturur.
        private static async Task VeterinerEkleAsync(
            ApplicationDbContext db, UserManager<ApplicationUser> yonetici,
            string eposta, string unvan, string ad, string soyad,
            int[] uzmanlikIdleri, int[] hizmetIdleri,
            (DayOfWeek Gun, int Baslangic, int Bitis)[] musaitlikler)
        {
            // Tüm veteriner hesaplarının şifresi: 123
            var kullanici = await KullaniciOlusturAsync(yonetici, eposta, "123", ad, soyad, Roller.Veteriner);

            var veteriner = new Veteriner
            {
                Unvan = unvan, Ad = ad, Soyad = soyad, KlinikId = 1, KullaniciId = kullanici.Id,
                Uzmanliklar = await db.Uzmanliklar.Where(u => uzmanlikIdleri.Contains(u.Id)).ToListAsync(),
                Hizmetler = await db.Hizmetler.Where(h => hizmetIdleri.Contains(h.Id)).ToListAsync(),
                MusaitlikSaatleri = musaitlikler.Select(m => new MusaitlikSaati
                {
                    Gun = m.Gun,
                    BaslangicSaati = new TimeOnly(m.Baslangic, 0),
                    BitisSaati = new TimeOnly(m.Bitis, 0)
                }).ToList()
            };

            db.Veterinerler.Add(veteriner);
            await db.SaveChangesAsync();
        }
    }
}
