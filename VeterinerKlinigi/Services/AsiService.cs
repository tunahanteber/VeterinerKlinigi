using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Dtos;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.Yardimcilar;

namespace VeterinerKlinigi.Services
{
    public class AsiService : IAsiService
    {
        private readonly ApplicationDbContext _db;

        public AsiService(ApplicationDbContext db)
        {
            _db = db;
        }

        public async Task<AsiTakvimiDto?> AsiTakvimiGetirAsync(int evcilHayvanId, string? sahipId)
        {
            var sorgu = _db.EvcilHayvanlar.AsNoTracking()
                .Include(e => e.AsiKayitlari)
                .Where(e => e.Id == evcilHayvanId);

            if (sahipId != null)
                sorgu = sorgu.Where(e => e.SahipId == sahipId); // yetki filtresi

            var hayvan = await sorgu.FirstOrDefaultAsync();
            return hayvan == null ? null : TakvimOlustur(hayvan);
        }

        public async Task<List<AsiTakvimiDto>> AsiTakvimiAdIleGetirAsync(string hayvanAdi, string sahipId)
        {
            var ad = hayvanAdi.Trim();

            // SQL Server varsayılan olarak büyük/küçük harf duyarsızdır: "pamuk" = "Pamuk"
            var hayvanlar = await _db.EvcilHayvanlar.AsNoTracking()
                .Include(e => e.AsiKayitlari)
                .Where(e => e.SahipId == sahipId && e.Ad == ad)
                .ToListAsync();

            return hayvanlar.Select(TakvimOlustur).ToList();
        }

        private static AsiTakvimiDto TakvimOlustur(EvcilHayvan hayvan)
        {
            var bugun = DateOnly.FromDateTime(DateTime.Today);

            AsiKaydiDto Donustur(AsiKaydi a)
            {
                int? kalanGun = a.SonrakiDozTarihi.HasValue
                    ? a.SonrakiDozTarihi.Value.DayNumber - bugun.DayNumber
                    : null;

                return new AsiKaydiDto
                {
                    Id = a.Id,
                    AsiAdi = a.AsiAdi,
                    YapilmaTarihi = a.YapilmaTarihi,
                    SonrakiDozTarihi = a.SonrakiDozTarihi,
                    KalanGun = kalanGun,
                    GecikmisMi = kalanGun < 0
                };
            }

            // Geçmiş: tüm aşılar, en yeniden en eskiye.
            var gecmis = hayvan.AsiKayitlari
                .OrderByDescending(a => a.YapilmaTarihi)
                .Select(Donustur)
                .ToList();

            // Yaklaşan: aynı aşı birden çok kez yapılmışsa sadece EN SON kaydın "sonraki doz"u geçerlidir.
            // (Kuduz aşısı 2025'te ve 2026'da yapıldıysa 2025 kaydının sonraki dozu artık önemsizdir.)
            var yaklasan = hayvan.AsiKayitlari
                .GroupBy(a => a.AsiAdi.Trim().ToLower())
                .Select(g => g.OrderByDescending(a => a.YapilmaTarihi).First())
                .Where(a => a.SonrakiDozTarihi.HasValue)
                .OrderBy(a => a.SonrakiDozTarihi)
                .Select(Donustur)
                .ToList();

            return new AsiTakvimiDto
            {
                EvcilHayvanId = hayvan.Id,
                HayvanAdi = hayvan.Ad,
                Tur = hayvan.Tur.GorunenAd(),
                GecmisAsilar = gecmis,
                YaklasanAsilar = yaklasan,
                SiradakiAsi = yaklasan.FirstOrDefault() // gecikmiş varsa önce o gelir
            };
        }
    }
}
