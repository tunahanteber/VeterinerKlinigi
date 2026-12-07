using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Dtos;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Services
{
    // Randevu ile ilgili TÜM iş kuralları burada. MVC sayfaları, REST API ve MCP aracı
    // bu sınıfı kullanır; böylece kurallar tek bir yerde yazılmış olur.
    public class RandevuService : IRandevuService
    {
        // Boş saatler 15 dakikalık adımlarla listelenir (09:00, 09:15, 09:30...).
        private const int SlotAraligiDakika = 15;

        // Saati "dolu" sayan durumlar. Reddedilen/iptal edilen randevular saati boşaltır.
        private static readonly RandevuDurumu[] AktifDurumlar = { RandevuDurumu.Bekliyor, RandevuDurumu.Onaylandi };

        private readonly ApplicationDbContext _db;

        public RandevuService(ApplicationDbContext db)
        {
            _db = db;
        }

        // =====================================================================
        //  UYGUN SAATLER
        // =====================================================================
        public async Task<UygunSaatlerSonucDto?> UygunSaatleriGetirAsync(int hizmetId, DateOnly tarih, int? veterinerId = null)
        {
            var hizmet = await _db.Hizmetler.AsNoTracking()
                .FirstOrDefaultAsync(h => h.Id == hizmetId && h.AktifMi);
            if (hizmet == null)
                return null;

            var sonuc = new UygunSaatlerSonucDto
            {
                HizmetId = hizmet.Id,
                HizmetAdi = hizmet.Ad,
                SureDakika = hizmet.SureDakika,
                Ucret = hizmet.Ucret,
                Tarih = tarih
            };

            if (tarih < DateOnly.FromDateTime(DateTime.Today))
            {
                sonuc.Bilgi = "Geçmiş bir tarih için randevu alınamaz.";
                return sonuc;
            }

            var klinikSaati = await KlinikSaatiGetirAsync(hizmet.KlinikId, tarih.DayOfWeek);
            if (klinikSaati == null || klinikSaati.KapaliMi)
            {
                sonuc.Bilgi = "Klinik bu gün kapalı.";
                return sonuc;
            }

            // LINQ: bu hizmeti verebilen veterinerleri, sadece o günkü müsaitlikleriyle birlikte getir.
            var gun = tarih.DayOfWeek;
            var sorgu = _db.Veterinerler.AsNoTracking()
                .Include(v => v.Uzmanliklar)
                .Include(v => v.MusaitlikSaatleri.Where(m => m.Gun == gun))
                .Where(v => v.Hizmetler.Any(h => h.Id == hizmetId));

            if (veterinerId.HasValue)
                sorgu = sorgu.Where(v => v.Id == veterinerId.Value);

            var veterinerler = await sorgu.OrderBy(v => v.Ad).ToListAsync();

            // O günkü dolu randevuları TEK sorguda çekiyoruz (her saat için ayrı sorgu atmamak için).
            var gunBasi = tarih.ToDateTime(TimeOnly.MinValue);
            var gunSonu = gunBasi.AddDays(1);
            var veterinerIdleri = veterinerler.Select(v => v.Id).ToList();

            var doluAraliklar = await _db.Randevular.AsNoTracking()
                .Where(r => veterinerIdleri.Contains(r.VeterinerId)
                         && AktifDurumlar.Contains(r.Durum)
                         && r.BaslangicZamani < gunSonu
                         && r.BitisZamani > gunBasi)
                .Select(r => new { r.VeterinerId, r.BaslangicZamani, r.BitisZamani })
                .ToListAsync();

            var simdi = DateTime.Now;

            foreach (var veteriner in veterinerler)
            {
                var bosSaatler = new SortedSet<TimeOnly>();

                foreach (var musaitlik in veteriner.MusaitlikSaatleri)
                {
                    // Hekimin müsaitliği ile kliniğin açık olduğu saatlerin KESİŞİMİ.
                    var baslangicDk = Dakika(EnGec(musaitlik.BaslangicSaati, klinikSaati.AcilisSaati));
                    var bitisDk = Dakika(EnErken(musaitlik.BitisSaati, klinikSaati.KapanisSaati));

                    // Hizmet süresi kadar yer olan her 15 dakikalık başlangıcı dene.
                    for (var dk = baslangicDk; dk + hizmet.SureDakika <= bitisDk; dk += SlotAraligiDakika)
                    {
                        var slotBaslangic = gunBasi.AddMinutes(dk);
                        var slotBitis = slotBaslangic.AddMinutes(hizmet.SureDakika);

                        if (slotBaslangic <= simdi)
                            continue; // geçmiş saat

                        // ÇAKIŞMA KURALI: iki aralık, biri diğeri bitmeden başlıyorsa çakışır.
                        // (mevcut.Başlangıç < yeni.Bitiş) VE (mevcut.Bitiş > yeni.Başlangıç)
                        var doluMu = doluAraliklar.Any(r => r.VeterinerId == veteriner.Id
                                                         && r.BaslangicZamani < slotBitis
                                                         && r.BitisZamani > slotBaslangic);
                        if (!doluMu)
                            bosSaatler.Add(TimeOnly.FromDateTime(slotBaslangic));
                    }
                }

                if (bosSaatler.Count > 0)
                {
                    sonuc.Hekimler.Add(new UygunHekimDto
                    {
                        VeterinerId = veteriner.Id,
                        VeterinerAdi = veteriner.AdSoyad,
                        Uzmanliklar = veteriner.Uzmanliklar.Select(u => u.Ad).OrderBy(a => a).ToList(),
                        BosSaatler = bosSaatler.ToList()
                    });
                }
            }

            if (sonuc.Hekimler.Count == 0)
                sonuc.Bilgi = "Bu tarihte seçilen hizmet için uygun hekim veya boş saat bulunamadı.";

            return sonuc;
        }

        // =====================================================================
        //  UYGUNLUK / ÇAKIŞMA KONTROLÜ
        // =====================================================================
        public async Task<string?> UygunlukKontrolEtAsync(int veterinerId, int hizmetId, int evcilHayvanId,
                                                         DateTime baslangic, int? haricTutulacakRandevuId = null)
        {
            var hizmet = await _db.Hizmetler.AsNoTracking().FirstOrDefaultAsync(h => h.Id == hizmetId);
            if (hizmet == null || !hizmet.AktifMi)
                return "Seçilen hizmet bulunamadı veya şu an verilmiyor.";

            var veteriner = await _db.Veterinerler.AsNoTracking()
                .Include(v => v.Hizmetler)
                .Include(v => v.MusaitlikSaatleri)
                .FirstOrDefaultAsync(v => v.Id == veterinerId);
            if (veteriner == null)
                return "Seçilen veteriner bulunamadı.";

            if (!veteriner.Hizmetler.Any(h => h.Id == hizmetId))
                return $"{veteriner.AdSoyad} '{hizmet.Ad}' hizmetini vermiyor.";

            if (baslangic <= DateTime.Now)
                return "Geçmiş bir tarih veya saate randevu alınamaz.";

            // Hizmet süresi çakışma hesabına dahil: bitiş = başlangıç + süre
            var bitis = baslangic.AddMinutes(hizmet.SureDakika);
            if (bitis.Date != baslangic.Date)
                return "Randevu aynı gün içinde bitmelidir.";

            var gun = baslangic.DayOfWeek;
            var baslangicSaati = TimeOnly.FromDateTime(baslangic);
            var bitisSaati = TimeOnly.FromDateTime(bitis);

            // 1) Klinik açık mı?
            var klinikSaati = await KlinikSaatiGetirAsync(hizmet.KlinikId, gun);
            if (klinikSaati == null || klinikSaati.KapaliMi)
                return "Klinik bu gün kapalı.";

            if (baslangicSaati < klinikSaati.AcilisSaati || bitisSaati > klinikSaati.KapanisSaati)
                return $"Klinik bu gün {Saat(klinikSaati.AcilisSaati)} - {Saat(klinikSaati.KapanisSaati)} saatleri arasında açık. " +
                       $"'{hizmet.Ad}' {hizmet.SureDakika} dakika sürdüğü için randevu {Saat(baslangicSaati)} - {Saat(bitisSaati)} arasına sığmıyor.";

            // 2) Hekim o saatte müsait mi? (tüm randevu süresi müsaitlik aralığının içinde olmalı)
            var musaitMi = veteriner.MusaitlikSaatleri.Any(m => m.Gun == gun
                                                             && m.BaslangicSaati <= baslangicSaati
                                                             && m.BitisSaati >= bitisSaati);
            if (!musaitMi)
            {
                var araliklar = veteriner.MusaitlikSaatleri
                    .Where(m => m.Gun == gun)
                    .OrderBy(m => m.BaslangicSaati)
                    .Select(m => $"{Saat(m.BaslangicSaati)}-{Saat(m.BitisSaati)}")
                    .ToList();

                return araliklar.Count == 0
                    ? $"{veteriner.AdSoyad} bu gün çalışmıyor."
                    : $"{veteriner.AdSoyad} bu gün sadece {string.Join(", ", araliklar)} saatlerinde müsait. " +
                      $"('{hizmet.Ad}' {hizmet.SureDakika} dakika sürüyor.)";
            }

            // 3) Hekimin başka bir randevusuyla çakışıyor mu?
            var hekimCakismasi = await _db.Randevular.AsNoTracking()
                .Where(r => r.VeterinerId == veterinerId
                         && AktifDurumlar.Contains(r.Durum)
                         && r.BaslangicZamani < bitis
                         && r.BitisZamani > baslangic
                         && (haricTutulacakRandevuId == null || r.Id != haricTutulacakRandevuId))
                .OrderBy(r => r.BaslangicZamani)
                .FirstOrDefaultAsync();

            if (hekimCakismasi != null)
                return $"{veteriner.AdSoyad} bu saatte dolu: {Saat(hekimCakismasi.BaslangicZamani)} - {Saat(hekimCakismasi.BitisZamani)} " +
                       $"arasında başka bir randevusu var. '{hizmet.Ad}' {hizmet.SureDakika} dakika sürdüğü için " +
                       $"{Saat(baslangic)} - {Saat(bitis)} aralığının tamamen boş olması gerekir.";

            // 4) Aynı evcil hayvanın aynı saatte başka randevusu var mı?
            var hayvanCakismasi = await _db.Randevular.AsNoTracking()
                .AnyAsync(r => r.EvcilHayvanId == evcilHayvanId
                            && AktifDurumlar.Contains(r.Durum)
                            && r.BaslangicZamani < bitis
                            && r.BitisZamani > baslangic
                            && (haricTutulacakRandevuId == null || r.Id != haricTutulacakRandevuId));

            if (hayvanCakismasi)
                return "Bu evcil hayvanın aynı saatlerde başka bir randevusu var.";

            return null; // her şey uygun
        }

        // =====================================================================
        //  RANDEVU OLUŞTURMA
        // =====================================================================
        public async Task<IslemSonucu<Randevu>> RandevuOlusturAsync(RandevuOlusturIstegi istek, string sahipId)
        {
            // YETKİ: hayvan bu üyeye ait değilse "bulunamadı" deriz (başkasının hayvanının varlığını bile belli etmeyiz).
            var hayvanVarMi = await _db.EvcilHayvanlar
                .AnyAsync(e => e.Id == istek.EvcilHayvanId && e.SahipId == sahipId);
            if (!hayvanVarMi)
                return IslemSonucu<Randevu>.Basarisiz("Evcil hayvan bulunamadı.");

            // Saniyeleri sıfırla (10:30:47 -> 10:30:00)
            var b = istek.Baslangic;
            var baslangic = new DateTime(b.Year, b.Month, b.Day, b.Hour, b.Minute, 0);

            var hata = await UygunlukKontrolEtAsync(istek.VeterinerId, istek.HizmetId, istek.EvcilHayvanId, baslangic);
            if (hata != null)
                return IslemSonucu<Randevu>.Basarisiz(hata);

            var hizmet = await _db.Hizmetler.AsNoTracking().FirstAsync(h => h.Id == istek.HizmetId);

            var randevu = new Randevu
            {
                EvcilHayvanId = istek.EvcilHayvanId,
                VeterinerId = istek.VeterinerId,
                HizmetId = istek.HizmetId,
                BaslangicZamani = baslangic,
                BitisZamani = baslangic.AddMinutes(hizmet.SureDakika),
                SureDakika = hizmet.SureDakika,   // o anki süre ve ücret kopyalanır
                Ucret = hizmet.Ucret,
                Durum = RandevuDurumu.Bekliyor,  // her randevu "Bekliyor" olarak başlar
                SahipNotu = string.IsNullOrWhiteSpace(istek.SahipNotu) ? null : istek.SahipNotu.Trim(),
                OlusturulmaTarihi = DateTime.Now
            };

            _db.Randevular.Add(randevu);
            await _db.SaveChangesAsync();

            return IslemSonucu<Randevu>.Basari(randevu);
        }

        // =====================================================================
        //  ONAY / RED / TAMAMLAMA / MUAYENE NOTU / İPTAL
        // =====================================================================
        public async Task<IslemSonucu<Randevu>> OnaylaAsync(int randevuId, string kullaniciId, bool adminMi)
        {
            var randevu = await YetkiliRandevuGetirAsync(randevuId, kullaniciId, adminMi);
            if (randevu == null)
                return IslemSonucu<Randevu>.Basarisiz("Randevu bulunamadı.");

            if (randevu.Durum != RandevuDurumu.Bekliyor)
                return IslemSonucu<Randevu>.Basarisiz("Sadece 'Bekliyor' durumundaki randevular onaylanabilir.");

            if (randevu.BaslangicZamani <= DateTime.Now)
                return IslemSonucu<Randevu>.Basarisiz("Saati geçmiş bir randevu onaylanamaz.");

            randevu.Durum = RandevuDurumu.Onaylandi;
            await _db.SaveChangesAsync();
            return IslemSonucu<Randevu>.Basari(randevu);
        }

        public async Task<IslemSonucu<Randevu>> ReddetAsync(int randevuId, string kullaniciId, bool adminMi, string? redNedeni)
        {
            var randevu = await YetkiliRandevuGetirAsync(randevuId, kullaniciId, adminMi);
            if (randevu == null)
                return IslemSonucu<Randevu>.Basarisiz("Randevu bulunamadı.");

            if (randevu.Durum != RandevuDurumu.Bekliyor)
                return IslemSonucu<Randevu>.Basarisiz("Sadece 'Bekliyor' durumundaki randevular reddedilebilir.");

            randevu.Durum = RandevuDurumu.Reddedildi;
            randevu.RedNedeni = string.IsNullOrWhiteSpace(redNedeni) ? null : redNedeni.Trim();
            await _db.SaveChangesAsync();
            return IslemSonucu<Randevu>.Basari(randevu);
        }

        public async Task<IslemSonucu<Randevu>> TamamlaAsync(int randevuId, string kullaniciId, bool adminMi)
        {
            var randevu = await YetkiliRandevuGetirAsync(randevuId, kullaniciId, adminMi);
            if (randevu == null)
                return IslemSonucu<Randevu>.Basarisiz("Randevu bulunamadı.");

            if (randevu.Durum != RandevuDurumu.Onaylandi)
                return IslemSonucu<Randevu>.Basarisiz("Sadece onaylanmış randevular tamamlanabilir.");

            if (randevu.BaslangicZamani > DateTime.Now)
                return IslemSonucu<Randevu>.Basarisiz("Randevu saati gelmeden randevu tamamlanamaz.");

            randevu.Durum = RandevuDurumu.Tamamlandi;
            await _db.SaveChangesAsync();
            return IslemSonucu<Randevu>.Basari(randevu);
        }

        public async Task<IslemSonucu<MuayeneNotu>> MuayeneNotuKaydetAsync(int randevuId, string kullaniciId, bool adminMi,
                                                                           string teshis, string? tedavi, string? oneriler)
        {
            var randevu = await YetkiliRandevuGetirAsync(randevuId, kullaniciId, adminMi);
            if (randevu == null)
                return IslemSonucu<MuayeneNotu>.Basarisiz("Randevu bulunamadı.");

            if (randevu.Durum != RandevuDurumu.Tamamlandi)
                return IslemSonucu<MuayeneNotu>.Basarisiz("Muayene notu sadece tamamlanan randevulara girilebilir.");

            if (string.IsNullOrWhiteSpace(teshis))
                return IslemSonucu<MuayeneNotu>.Basarisiz("Bulgular / teşhis alanı zorunludur.");

            // Not yoksa oluştur, varsa güncelle.
            var not = randevu.MuayeneNotu ?? new MuayeneNotu { RandevuId = randevu.Id };
            not.Teshis = teshis.Trim();
            not.Tedavi = string.IsNullOrWhiteSpace(tedavi) ? null : tedavi.Trim();
            not.Oneriler = string.IsNullOrWhiteSpace(oneriler) ? null : oneriler.Trim();
            not.OlusturulmaTarihi = DateTime.Now;

            if (randevu.MuayeneNotu == null)
                _db.MuayeneNotlari.Add(not);

            await _db.SaveChangesAsync();
            return IslemSonucu<MuayeneNotu>.Basari(not);
        }

        public async Task<IslemSonucu<Randevu>> IptalEtAsync(int randevuId, string sahipId)
        {
            // Sadece kendi hayvanının randevusunu iptal edebilir.
            var randevu = await _db.Randevular
                .FirstOrDefaultAsync(r => r.Id == randevuId && r.EvcilHayvan!.SahipId == sahipId);
            if (randevu == null)
                return IslemSonucu<Randevu>.Basarisiz("Randevu bulunamadı.");

            if (randevu.Durum != RandevuDurumu.Bekliyor && randevu.Durum != RandevuDurumu.Onaylandi)
                return IslemSonucu<Randevu>.Basarisiz("Bu randevu iptal edilemez.");

            if (randevu.BaslangicZamani <= DateTime.Now)
                return IslemSonucu<Randevu>.Basarisiz("Saati geçmiş bir randevu iptal edilemez.");

            randevu.Durum = RandevuDurumu.IptalEdildi;
            await _db.SaveChangesAsync();
            return IslemSonucu<Randevu>.Basari(randevu);
        }

        // =====================================================================
        //  YARDIMCI METOTLAR
        // =====================================================================

        // YETKİ: Admin her randevuyu, veteriner sadece KENDİ randevusunu getirebilir.
        private Task<Randevu?> YetkiliRandevuGetirAsync(int randevuId, string kullaniciId, bool adminMi)
        {
            return _db.Randevular
                .Include(r => r.Veteriner)
                .Include(r => r.MuayeneNotu)
                .FirstOrDefaultAsync(r => r.Id == randevuId
                                       && (adminMi || r.Veteriner!.KullaniciId == kullaniciId));
        }

        private Task<KlinikCalismaSaati?> KlinikSaatiGetirAsync(int klinikId, DayOfWeek gun)
        {
            return _db.KlinikCalismaSaatleri.AsNoTracking()
                .FirstOrDefaultAsync(c => c.KlinikId == klinikId && c.Gun == gun);
        }

        private static int Dakika(TimeOnly saat) => saat.Hour * 60 + saat.Minute;
        private static TimeOnly EnGec(TimeOnly a, TimeOnly b) => a > b ? a : b;
        private static TimeOnly EnErken(TimeOnly a, TimeOnly b) => a < b ? a : b;
        private static string Saat(TimeOnly t) => t.ToString("HH:mm");
        private static string Saat(DateTime t) => t.ToString("HH:mm");
    }
}
