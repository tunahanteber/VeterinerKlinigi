using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigi.Dtos;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Controllers.Api
{
    // Sadece Admin. (Üye/Veteriner -> 403, giriş yok -> 401)
    [Route("api/raporlar")]
    [Authorize(Roles = Roller.Admin)]
    public class RaporlarApiController : ApiControllerBase
    {
        private readonly IRaporService _raporServisi;

        public RaporlarApiController(IRaporService raporServisi)
        {
            _raporServisi = raporServisi;
        }

        /// GET /api/raporlar/hizmet-ciro
        /// GET /api/raporlar/hizmet-ciro?baslangic=2026-12-01&bitis=2026-12-31
        /// Hizmet türüne göre randevu sayısı ve ciro raporu (RaporService içinde LINQ GroupBy).
        [HttpGet("hizmet-ciro")]
        [ProducesResponseType(typeof(HizmetCiroRaporuDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        public async Task<ActionResult<HizmetCiroRaporuDto>> HizmetCiro([FromQuery] DateOnly? baslangic, [FromQuery] DateOnly? bitis)
        {
            if (baslangic.HasValue && bitis.HasValue && baslangic > bitis)
                return Hata(400, "Hatalı tarih aralığı", "Başlangıç tarihi bitiş tarihinden sonra olamaz.");

            var satirlar = await _raporServisi.HizmetBazliRaporAsync(baslangic, bitis);

            return Ok(new HizmetCiroRaporuDto
            {
                Baslangic = baslangic,
                Bitis = bitis,
                ToplamRandevu = satirlar.Sum(s => s.ToplamRandevu),
                ToplamCiro = satirlar.Sum(s => s.Ciro),
                Hizmetler = satirlar
            });
        }
    }
}
