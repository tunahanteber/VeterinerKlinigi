using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Dtos;

namespace VeterinerKlinigi.Controllers.Api
{
    [Route("api/hizmetler")]
    public class HizmetlerApiController : ApiControllerBase
    {
        private readonly ApplicationDbContext _db;

        public HizmetlerApiController(ApplicationDbContext db)
        {
            _db = db;
        }

        /// GET /api/hizmetler              -> sadece aktif hizmetler
        /// GET /api/hizmetler?sadeceAktif=false -> pasifler dahil hepsi
        [HttpGet]
        [ProducesResponseType(typeof(List<HizmetDto>), StatusCodes.Status200OK)]
        public async Task<ActionResult<List<HizmetDto>>> Listele([FromQuery] bool sadeceAktif = true)
        {
            var sorgu = _db.Hizmetler.AsNoTracking();
            if (sadeceAktif)
                sorgu = sorgu.Where(h => h.AktifMi);

            var liste = await sorgu
                .OrderBy(h => h.Ad)
                .Select(h => new HizmetDto
                {
                    Id = h.Id,
                    Ad = h.Ad,
                    Aciklama = h.Aciklama,
                    SureDakika = h.SureDakika,
                    Ucret = h.Ucret,
                    AktifMi = h.AktifMi,
                    VeterinerSayisi = h.Veterinerler.Count
                })
                .ToListAsync();

            return Ok(liste);
        }

        /// GET /api/hizmetler/3
        [HttpGet("{id:int}")]
        [ProducesResponseType(typeof(HizmetDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        public async Task<ActionResult<HizmetDto>> Getir(int id)
        {
            var hizmet = await _db.Hizmetler.AsNoTracking()
                .Where(h => h.Id == id)
                .Select(h => new HizmetDto
                {
                    Id = h.Id,
                    Ad = h.Ad,
                    Aciklama = h.Aciklama,
                    SureDakika = h.SureDakika,
                    Ucret = h.Ucret,
                    AktifMi = h.AktifMi,
                    VeterinerSayisi = h.Veterinerler.Count
                })
                .FirstOrDefaultAsync();

            return hizmet == null
                ? Hata(404, "Bulunamadı", $"{id} numaralı hizmet bulunamadı.")
                : Ok(hizmet);
        }
    }
}
