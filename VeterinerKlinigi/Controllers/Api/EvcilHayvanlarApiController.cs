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
    // Giriş gerektirir. Giriş yapılmamışsa 401, yetki yoksa 403 döner (Program.cs'teki ayar).
    [Route("api/evcilhayvanlar")]
    [Authorize]
    public class EvcilHayvanlarApiController : ApiControllerBase
    {
        private readonly ApplicationDbContext _db;
        private readonly UserManager<ApplicationUser> _kullaniciYoneticisi;
        private readonly IAsiService _asiServisi;

        public EvcilHayvanlarApiController(ApplicationDbContext db, UserManager<ApplicationUser> kullaniciYoneticisi,
                                           IAsiService asiServisi)
        {
            _db = db;
            _kullaniciYoneticisi = kullaniciYoneticisi;
            _asiServisi = asiServisi;
        }

        /// GET /api/evcilhayvanlar  -> giriş yapan üyenin kendi hayvanları
        [HttpGet]
        [Authorize(Roles = Roller.Uye)]
        [ProducesResponseType(typeof(List<EvcilHayvanDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        public async Task<ActionResult<List<EvcilHayvanDto>>> Benimkiler()
        {
            var kullaniciId = _kullaniciYoneticisi.GetUserId(User)!;
            var hayvanlar = await _db.EvcilHayvanlar.AsNoTracking()
                .Where(e => e.SahipId == kullaniciId)
                .OrderBy(e => e.Ad)
                .ToListAsync();

            return Ok(hayvanlar.Select(EvcilHayvanDto.Olustur).ToList());
        }

        /// GET /api/evcilhayvanlar/1/asi-takvimi
        /// Bir evcil hayvanın aşı geçmişini ve yaklaşan aşılarını getirir (AsiService).
        /// Üye sadece kendi hayvanını görebilir; Admin ve Veteriner tüm hayvanları görebilir.
        [HttpGet("{id:int}/asi-takvimi")]
        [ProducesResponseType(typeof(AsiTakvimiDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        public async Task<ActionResult<AsiTakvimiDto>> AsiTakvimi(int id)
        {
            var personelMi = User.IsInRole(Roller.Admin) || User.IsInRole(Roller.Veteriner);
            var sahipFiltresi = personelMi ? null : _kullaniciYoneticisi.GetUserId(User);

            var takvim = await _asiServisi.AsiTakvimiGetirAsync(id, sahipFiltresi);

            // Başkasının hayvanı da olsa, hiç olmasa da aynı cevap: 404 (varlığını belli etmeyiz).
            return takvim == null
                ? Hata(404, "Bulunamadı", $"{id} numaralı evcil hayvan bulunamadı.")
                : Ok(takvim);
        }
    }
}
