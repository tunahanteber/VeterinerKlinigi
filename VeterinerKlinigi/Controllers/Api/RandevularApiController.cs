using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Dtos;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Controllers.Api
{
    [Route("api/randevular")]
    [Authorize]
    public class RandevularApiController : ApiControllerBase
    {
        private readonly ApplicationDbContext _db;
        private readonly UserManager<ApplicationUser> _kullaniciYoneticisi;
        private readonly IRandevuService _randevuServisi;

        public RandevularApiController(ApplicationDbContext db, UserManager<ApplicationUser> kullaniciYoneticisi,
                                       IRandevuService randevuServisi)
        {
            _db = db;
            _kullaniciYoneticisi = kullaniciYoneticisi;
            _randevuServisi = randevuServisi;
        }

        private string KullaniciId => _kullaniciYoneticisi.GetUserId(User)!;

        // YETKİ: Admin hepsini, Veteriner kendi randevularını, Üye kendi hayvanlarının randevularını görür.
        private IQueryable<Randevu> YetkiliRandevular()
        {
            IQueryable<Randevu> sorgu = _db.Randevular.AsNoTracking()
                .Include(r => r.EvcilHayvan)
                .Include(r => r.Hizmet)
                .Include(r => r.Veteriner)
                .Include(r => r.MuayeneNotu);

            var kullaniciId = KullaniciId;
            if (User.IsInRole(Roller.Admin))
                return sorgu;
            if (User.IsInRole(Roller.Veteriner))
                return sorgu.Where(r => r.Veteriner!.KullaniciId == kullaniciId);
            return sorgu.Where(r => r.EvcilHayvan!.SahipId == kullaniciId);
        }

        /// GET /api/randevular
        /// GET /api/randevular?durum=Bekliyor&tarih=2026-12-11
        [HttpGet]
        [ProducesResponseType(typeof(List<RandevuDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<ActionResult<List<RandevuDto>>> Listele([FromQuery] RandevuDurumu? durum, [FromQuery] DateOnly? tarih)
        {
            var sorgu = YetkiliRandevular();

            if (durum.HasValue)
                sorgu = sorgu.Where(r => r.Durum == durum.Value);

            if (tarih.HasValue)
            {
                var gunBasi = tarih.Value.ToDateTime(TimeOnly.MinValue);
                var gunSonu = gunBasi.AddDays(1);
                sorgu = sorgu.Where(r => r.BaslangicZamani >= gunBasi && r.BaslangicZamani < gunSonu);
            }

            var liste = await sorgu.OrderBy(r => r.BaslangicZamani).ToListAsync();
            return Ok(liste.Select(RandevuDto.Olustur).ToList());
        }

        /// GET /api/randevular/5
        [HttpGet("{id:int}")]
        [ProducesResponseType(typeof(RandevuDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        public async Task<ActionResult<RandevuDto>> Getir(int id)
        {
            var randevu = await YetkiliRandevular().FirstOrDefaultAsync(r => r.Id == id);
            return randevu == null
                ? Hata(404, "Bulunamadı", $"{id} numaralı randevu bulunamadı.")
                : Ok(RandevuDto.Olustur(randevu));
        }

        /// POST /api/randevular   (sadece Üye)
        /// Gövde: { "evcilHayvanId": 1, "hizmetId": 1, "veterinerId": 1, "baslangic": "2026-12-14T10:00:00", "sahipNotu": "..." }
        /// Başarılı -> 201 Created (Location başlığında yeni randevunun adresi)
        /// Çakışma veya kural ihlali -> 400 Bad Request (nedeni "detail" alanında)
        [HttpPost]
        [Authorize(Roles = Roller.Uye)]
        [ProducesResponseType(typeof(RandevuDto), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        public async Task<ActionResult<RandevuDto>> Olustur([FromBody] RandevuOlusturIstegi istek)
        {
            // Model doğrulaması [ApiController] tarafından otomatik yapılır (geçersizse 400).
            var sonuc = await _randevuServisi.RandevuOlusturAsync(istek, KullaniciId);

            if (!sonuc.Basarili)
                return Hata(400, "Randevu oluşturulamadı", sonuc.Hata!);

            var randevu = await YetkiliRandevular().FirstAsync(r => r.Id == sonuc.Veri!.Id);
            return CreatedAtAction(nameof(Getir), new { id = randevu.Id }, RandevuDto.Olustur(randevu)); // 201
        }
    }
}
