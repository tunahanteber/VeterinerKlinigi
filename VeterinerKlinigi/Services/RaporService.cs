using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Dtos;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Services
{
    public class RaporService : IRaporService
    {
        private readonly ApplicationDbContext _db;

        public RaporService(ApplicationDbContext db)
        {
            _db = db;
        }

        public async Task<List<HizmetRaporDto>> HizmetBazliRaporAsync(DateOnly? baslangic, DateOnly? bitis)
        {
            var randevular = _db.Randevular.AsNoTracking();

            // LINQ filtreleme: tarih aralığı
            if (baslangic.HasValue)
            {
                var bas = baslangic.Value.ToDateTime(TimeOnly.MinValue);
                randevular = randevular.Where(r => r.BaslangicZamani >= bas);
            }
            if (bitis.HasValue)
            {
                var bit = bitis.Value.AddDays(1).ToDateTime(TimeOnly.MinValue); // bitiş günü dahil
                randevular = randevular.Where(r => r.BaslangicZamani < bit);
            }

            // LINQ gruplama: her hizmet için sayı ve ciro (SQL'de GROUP BY olarak çalışır)
            return await randevular
                .GroupBy(r => new { r.HizmetId, r.Hizmet!.Ad })
                .Select(g => new HizmetRaporDto
                {
                    HizmetId = g.Key.HizmetId,
                    HizmetAdi = g.Key.Ad,
                    ToplamRandevu = g.Count(),
                    TamamlananRandevu = g.Count(r => r.Durum == RandevuDurumu.Tamamlandi),
                    Ciro = g.Where(r => r.Durum == RandevuDurumu.Onaylandi || r.Durum == RandevuDurumu.Tamamlandi)
                            .Sum(r => r.Ucret)
                })
                .OrderByDescending(x => x.Ciro)
                .ToListAsync();
        }
    }
}
