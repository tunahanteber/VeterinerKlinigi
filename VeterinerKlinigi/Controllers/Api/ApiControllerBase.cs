using Microsoft.AspNetCore.Mvc;

namespace VeterinerKlinigi.Controllers.Api
{
    // Tüm API controller'larının ortak atası.
    // [ApiController]: model doğrulaması başarısızsa otomatik 400 Bad Request döner,
    //                  [FromBody]/[FromQuery] kaynaklarını otomatik çıkarır.
    // ControllerBase: View desteği OLMAYAN, sadece veri (JSON) döndüren controller.
    [ApiController]
    [Produces("application/json")]
    public abstract class ApiControllerBase : ControllerBase
    {
        // Standart hata gövdesi (RFC 7807 "ProblemDetails"): { status, title, detail }
        protected ObjectResult Hata(int durumKodu, string baslik, string detay) =>
            Problem(detail: detay, statusCode: durumKodu, title: baslik);
    }
}
