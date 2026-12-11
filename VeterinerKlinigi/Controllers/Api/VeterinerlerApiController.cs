using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Dtos;
using VeterinerKlinigi.Services;
using VeterinerKlinigi.Yardimcilar;

namespace VeterinerKlinigi.Controllers.Api
{
    // Herkese açık uçlar: veteriner listesi, detay ve belirli tarih/hizmet için uygun hekimler.
    [Route("api/veterinerler")]
    public class VeterinerlerApiController : ApiControllerBase
    {
        private readonly ApplicationDbContext _db;
        private readonly IRandevuService _randevuServisi;

        public VeterinerlerApiController(ApplicationDbContext db, IRandevuService randevuServisi)
        {
            _db = db;
            _randevuServisi = randevuServisi;
        }

        /// GET /api/veterinerler
        /// GET /api/veterinerler?hizmetId=3
        /// GET /api/veterinerler?uzmanlik=cerrahi
        /// Tüm veteriner hekimleri listeler; isteğe bağlı LINQ filtreleri: hizmet ve uzmanlık.
        [HttpGet]
        [ProducesResponseType(typeof(List<VeterinerDto>), StatusCodes.Status200OK)]
        public async Task<ActionResult<List<VeterinerDto>>> Listele([FromQuery] int? hizmetId, [FromQuery] string? uzmanlik)
        {
            var sorgu = _db.Veterinerler.AsNoTracking();

            if (hizmetId.HasValue)
                sorgu = sorgu.Where(v => v.Hizmetler.Any(h => h.Id == hizmetId.Value));

            if (!string.IsNullOrWhiteSpace(uzmanlik))
                sorgu = sorgu.Where(v => v.Uzmanliklar.Any(u => u.Ad.Contains(uzmanlik)));

            // LINQ Select ile doğrudan DTO'ya projeksiyon: SQL'den sadece gereken sütunlar gelir.
            var liste = await sorgu
                .OrderBy(v => v.Ad).ThenBy(v => v.Soyad)
                .Select(v => new VeterinerDto
                {
                    Id = v.Id,
                    Unvan = v.Unvan,
                    Ad = v.Ad,
                    Soyad = v.Soyad,
                    Uzmanliklar = v.Uzmanliklar.OrderBy(u => u.Ad).Select(u => u.Ad).ToList(),
                    Hizmetler = v.Hizmetler.OrderBy(h => h.Ad).Select(h => h.Ad).ToList()
                })
                .ToListAsync();

            return Ok(liste); // 200
        }

        /// GET /api/veterinerler/2
        [HttpGet("{id:int}")]
        [ProducesResponseType(typeof(VeterinerDetayDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        public async Task<ActionResult<VeterinerDetayDto>> Getir(int id)
        {
            var v = await _db.Veterinerler.AsNoTracking()
                .Include(x => x.Uzmanliklar)
                .Include(x => x.Hizmetler)
                .Include(x => x.MusaitlikSaatleri)
                .FirstOrDefaultAsync(x => x.Id == id);

            if (v == null)
                return Hata(404, "Bulunamadı", $"{id} numaralı veteriner bulunamadı."); // 404

            return Ok(new VeterinerDetayDto
            {
                Id = v.Id,
                Unvan = v.Unvan,
                Ad = v.Ad,
                Soyad = v.Soyad,
                Telefon = v.Telefon,
                Biyografi = v.Biyografi,
                Uzmanliklar = v.Uzmanliklar.Select(u => u.Ad).OrderBy(a => a).ToList(),
                Hizmetler = v.Hizmetler.Select(h => h.Ad).OrderBy(a => a).ToList(),
                Musaitlikler = v.MusaitlikSaatleri
                    .OrderBy(m => m.Gun.HaftaSirasi())
                    .Select(m => new MusaitlikDto { Gun = m.Gun.TurkceAd(), Baslangic = m.BaslangicSaati, Bitis = m.BitisSaati })
                    .ToList()
            });
        }

        /// GET /api/veterinerler/uygun?hizmetId=1&tarih=2026-12-14
        /// Belirli bir tarihte, seçilen hizmet için uygun hekimleri ve boş saatlerini getirir.
        /// Hesaplama, MVC sayfalarının da kullandığı RandevuService'te yapılır (iş kuralları tek yerde).
        [HttpGet("uygun")]
        [ProducesResponseType(typeof(UygunSaatlerSonucDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        public async Task<ActionResult<UygunSaatlerSonucDto>> UygunHekimler([FromQuery] int? hizmetId, [FromQuery] DateOnly? tarih)
        {
            if (hizmetId is null or <= 0 || tarih is null)
                return Hata(400, "Eksik veya hatalı parametre", "hizmetId ve tarih (yyyy-AA-gg biçiminde) zorunludur."); // 400

            var sonuc = await _randevuServisi.UygunSaatleriGetirAsync(hizmetId.Value, tarih.Value);
            if (sonuc == null)
                return Hata(404, "Bulunamadı", $"{hizmetId} numaralı aktif bir hizmet bulunamadı."); // 404

            return Ok(sonuc); // 200
        }
    }
}
